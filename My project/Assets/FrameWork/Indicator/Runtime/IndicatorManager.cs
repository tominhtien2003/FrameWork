using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    /// <summary>Selects the nearest interaction and places a shared view on a screen-space Canvas.</summary>
    public class IndicatorManager : MonoBehaviour
    {
        [SerializeField] private Transform observer;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private IndicatorContainerView view;
        [SerializeField] private bool autoSelectNearest = true;
        [SerializeField, Min(0f)] private float selectionInterval = 0.1f;
        [SerializeField] private Vector2 screenPadding = new Vector2(16f, 16f);
        [Header("Selection Stability")]
        [Tooltip("Chờ ứng viên cùng priority ổn định đủ lâu trước khi đổi. Không trì hoãn nếu target hiện tại không còn hợp lệ.")]
        [SerializeField, Min(0f)] private float targetSwitchDelay = 0.15f;
        [Tooltip("Target cùng priority phải gần hơn ít nhất khoảng này, tính theo đơn vị world.")]
        [SerializeField, Min(0f)] private float switchDistanceAdvantage = 0.25f;
        [Header("Line of Sight")]
        [Tooltip("Tắt mặc định. Bật để loại target bị vật cản che; trigger không chặn tia.")]
        [SerializeField] private bool requireLineOfSight;
        [SerializeField] private bool usePhysics2D;
        [SerializeField] private LayerMask obstacleLayers = -1;
        [SerializeField] private Transform sightOrigin;
        [Tooltip("Offset theo trục World, cộng vào Sight Origin hoặc Observer.")]
        [SerializeField] private Vector3 sightOffset;
        [Tooltip("Root nhân vật cần bỏ qua collider. Để trống dùng Observer.")]
        [SerializeField] private Transform ignoreObserverRoot;

        private readonly List<IndicatorTarget> candidates = new List<IndicatorTarget>();
        private float nextSelectionTime;
        private IndicatorTarget currentTarget;
        private bool changingSelection;
        private bool hasPendingSelection;
        private IndicatorTarget pendingSelection;
        private IndicatorTarget switchCandidate;
        private float switchCandidateSince;
        [Tooltip("Số tia tối đa mỗi frame. 0 kiểm tra toàn bộ. Giá trị dương luân phiên ứng viên.")]
        [SerializeField, Min(0)] private int rayBudget;
        private int sightFrame = -1, rays, cursor;
        private readonly Dictionary<IndicatorTarget,bool> visible = new();
        public int RayBudget { get => rayBudget; set { rayBudget = Mathf.Max(0, value); visible.Clear(); } }
        public int RaysThisFrame => sightFrame == Time.frameCount ? rays : 0;

        private const int SightHitCapacity = 64;
        private RaycastHit[] sightHits;
        private RaycastHit2D[] sightHits2D;

        public Transform Observer { get => observer; set { observer = value; nextSelectionTime = 0f; switchCandidate = null; } }
        public Camera WorldCamera { get => worldCamera; set => worldCamera = value; }
        public IndicatorTarget CurrentTarget => currentTarget;
        public event Action<IndicatorTarget> SelectionChanged;

        protected virtual void OnEnable()
        {
            nextSelectionTime = 0f;
            visible.Clear();
            switchCandidate = null;
            if (changingSelection)
            {
                // Preserve the queued deselection if a callback disables and immediately re-enables us.
                return;
            }
            currentTarget = null;
            hasPendingSelection = false;
            pendingSelection = null;
            if (view != null)
            {
                view.Clear();
            }
        }

        private IndicatorTarget verifiedTarget;

        protected virtual void LateUpdate()
        {
            verifiedTarget = null;
            if (hasPendingSelection)
            {
                ChangeSelection(pendingSelection);
            }
            if (autoSelectNearest && Time.unscaledTime >= nextSelectionTime)
            {
                nextSelectionTime = Time.unscaledTime + Mathf.Max(0f, selectionInterval);
                var next = FindNearestTarget();
                if (next != currentTarget || GetType() != typeof(IndicatorManager)) verifiedTarget = null;
                ChangeSelection(next);
            }

            if (currentTarget != null && currentTarget != verifiedTarget && !currentTarget.CanInteract(observer))
            {
                ChangeSelection(null);
            }

            UpdateDisplay();
            verifiedTarget = null;
        }

        protected virtual IndicatorTarget FindNearestTarget()
        {
            if (observer == null)
            {
                return null;
            }

            // Snapshot registration before calling overridable gameplay rules, which may remove targets.
            candidates.Clear();
            candidates.AddRange(IndicatorTarget.ActiveTargets);
            if (rayBudget > 0 && requireLineOfSight)
            {
                if (visible.Count > candidates.Count * 2 + 16) visible.Clear();
                Vector3 sightObserverPosition = observer.position;
                for (int n = 0; n < candidates.Count && RaysThisFrame < rayBudget; n++)
                {
                    if (cursor >= candidates.Count) cursor = 0;
                    var item = candidates[cursor++];
                    if (item != null && (sightObserverPosition - item.RegisteredTransform.position).sqrMagnitude <= item.Range * item.Range)
                        CheckSight(item);
                }
            }
            IndicatorTarget closest = null;
            float closestDistance = float.PositiveInfinity;
            bool currentEligible = false;
            float currentDistance = float.PositiveInfinity;
            Vector3 observerPosition = observer.position;
            for (int i = 0; i < candidates.Count; i++)
            {
                IndicatorTarget target = candidates[i];
                if (target == null)
                {
                    continue;
                }
                float distance = (observerPosition - target.RegisteredTransform.position).sqrMagnitude;
                float range = target.Range;
                // Reject distant targets before evaluating custom gameplay availability rules.
                if (!(distance <= range * range)) continue;
                bool canCompete = closest == null || target.Priority > closest.Priority ||
                    target.Priority == closest.Priority && distance < closestDistance;
                if (target != currentTarget && !canCompete) continue;
                // A later gameplay callback can invalidate an earlier visibility result.
                verifiedTarget = null;
                if (!target.CanInteract(observer) || !HasLineOfSight(target)) continue;
                if (target == currentTarget) { verifiedTarget = target; currentEligible = true; currentDistance = distance; }
                if (closest == null || target.Priority > closest.Priority || target.Priority == closest.Priority && distance < closestDistance)
                {
                    closestDistance = distance;
                    closest = target;
                }
            }
            if (!currentEligible || currentTarget == null || closest == null || closest == currentTarget || closest.Priority > currentTarget.Priority)
            {
                switchCandidate = null;
                return closest;
            }
            float advantage = Mathf.Max(0f, switchDistanceAdvantage);
            if (Mathf.Sqrt(currentDistance) - Mathf.Sqrt(closestDistance) < advantage)
            {
                switchCandidate = null;
                return currentTarget;
            }
            if (switchCandidate != closest) { switchCandidate = closest; switchCandidateSince = Time.unscaledTime; }
            if (Time.unscaledTime - switchCandidateSince < Mathf.Max(0f, targetSwitchDelay)) return currentTarget;
            switchCandidate = null;
            return closest;
        }

        /// <summary>Kiểm tra tia tới điểm neo. Không cấp phát mảng theo từng lần quét.</summary>
        protected virtual bool HasLineOfSight(IndicatorTarget target)
        {
            if (!requireLineOfSight) return true;
            if (rayBudget > 0 && RaysThisFrame >= rayBudget)
                return visible.TryGetValue(target, out bool previous) && previous;
            return CheckSight(target);
        }

        private bool CheckSight(IndicatorTarget target)
        {
            if (sightFrame != Time.frameCount) { sightFrame = Time.frameCount; rays = 0; }
            rays++;
            bool result = CastSight(target);
            if (rayBudget > 0) visible[target] = result;
            return result;
        }

        private bool CastSight(IndicatorTarget target)
        {
            Transform originTransform = sightOrigin != null ? sightOrigin : observer;
            if (target == null || originTransform == null) return false;
            Vector3 origin = originTransform.position + sightOffset;
            Vector3 destination = target.WorldPosition;
            if (usePhysics2D)
            {
                sightHits2D ??= new RaycastHit2D[SightHitCapacity];
                var filter = new ContactFilter2D { useTriggers = false };
                filter.SetLayerMask(obstacleLayers);
                int count = Physics2D.Linecast(origin, destination, filter, sightHits2D);
                for (int index = 0; index < count; index++)
                    if (BlocksSight(sightHits2D[index].transform, target)) return false;
                return count < sightHits2D.Length;
            }
            Vector3 delta = destination - origin;
            float distance = delta.magnitude;
            if (distance < 0.0001f) return true;
            sightHits ??= new RaycastHit[SightHitCapacity];
            int hits = Physics.RaycastNonAlloc(origin, delta / distance, sightHits, distance, obstacleLayers, QueryTriggerInteraction.Ignore);
            for (int index = 0; index < hits; index++)
                if (BlocksSight(sightHits[index].transform, target)) return false;
            // Bộ đệm đầy có thể bỏ sót vật cản; ưu tiên ẩn thay vì cho tương tác xuyên tường.
            return hits < sightHits.Length;
        }

        private bool BlocksSight(Transform hit, IndicatorTarget target)
        {
            if (hit == null) return false;
            Transform ignored = ignoreObserverRoot != null ? ignoreObserverRoot : observer;
            if (ignored != null && (hit == ignored || hit.IsChildOf(ignored))) return false;
            Transform root = target.transform;
            if (hit == root || hit.IsChildOf(root)) return false;
            if (root.IsChildOf(hit) && (observer == null || !observer.IsChildOf(hit))) return false;
            return true;
        }

        /// <summary>Display a target explicitly until automatic selection is enabled again.</summary>
        public void Display(IndicatorTarget target)
        {
            switchCandidate = null;
            autoSelectNearest = false;
            ChangeSelection(target);
            UpdateDisplay();
        }

        public void Hide()
        {
            switchCandidate = null;
            autoSelectNearest = false;
            ChangeSelection(null);
        }

        public void EnableAutomaticSelection()
        {
            autoSelectNearest = true;
            nextSelectionTime = 0f;
        }

        protected virtual void ChangeSelection(IndicatorTarget next)
        {
            pendingSelection = next;
            hasPendingSelection = true;
            if (changingSelection)
            {
                return;
            }

            changingSelection = true;
            try
            {
                // Callbacks may request another target. Apply the latest request without recursion.
                // A bounded drain prevents pathological callbacks from freezing the main thread.
                for (int transition = 0; hasPendingSelection && transition < 16; transition++)
                {
                    next = pendingSelection;
                    hasPendingSelection = false;
                    if (ReferenceEquals(currentTarget, next))
                    {
                        continue;
                    }

                    IndicatorTarget previous = currentTarget;
                    currentTarget = null;
                    if (view != null)
                    {
                        view.Clear();
                    }
                    if (previous != null)
                    {
                        previous.SetSelected(false);
                    }
                    if (!hasPendingSelection && isActiveAndEnabled && next != null && next.CanInteract(observer))
                    {
                        currentTarget = next;
                        next.SetSelected(true);
                        // A listener can ask to display the target we just selected.
                        if (hasPendingSelection && ReferenceEquals(pendingSelection, next))
                            hasPendingSelection = false;
                        if (currentTarget == null || !currentTarget.CanInteract(observer) || !isActiveAndEnabled)
                        {
                            if (!hasPendingSelection || !isActiveAndEnabled)
                            {
                                pendingSelection = null;
                                hasPendingSelection = true;
                            }
                        }
                        else if (!hasPendingSelection && view != null)
                        {
                            view.Bind(currentTarget);
                        }
                    }
                    SelectionChanged?.Invoke(currentTarget);
                }
            }
            finally
            {
                changingSelection = false;
            }
        }

        protected virtual void UpdateDisplay()
        {
            if (view == null)
            {
                return;
            }
            bool visible = view.isActiveAndEnabled && currentTarget != null &&
                currentTarget.isActiveAndEnabled && !currentTarget.IsDismissed && (verifiedTarget == currentTarget || HasLineOfSight(currentTarget));
            if (!visible)
            {
                view.SetVisible(false);
                return;
            }

            Camera camera = worldCamera != null ? worldCamera : Camera.main;
            RectTransform rect = view.RectTransform;
            Canvas canvas = view.ParentCanvas;
            RectTransform parent = rect.parent as RectTransform;
            if (camera == null || canvas == null || !canvas.isActiveAndEnabled || parent == null)
            {
                view.SetVisible(false);
                return;
            }

            var mode = canvas.renderMode;
            if (mode == RenderMode.WorldSpace)
            {
                view.SetVisible(false);
                return;
            }
            Vector3 screen = camera.WorldToScreenPoint(currentTarget.WorldPosition);
            Rect viewport = camera.pixelRect;
            viewport.xMin += Mathf.Max(0f, screenPadding.x);
            viewport.xMax -= Mathf.Max(0f, screenPadding.x);
            viewport.yMin += Mathf.Max(0f, screenPadding.y);
            viewport.yMax -= Mathf.Max(0f, screenPadding.y);
            if (screen.z <= camera.nearClipPlane || !viewport.Contains((Vector2)screen))
            {
                view.SetVisible(false);
                return;
            }

            Camera uiCamera = mode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (mode == RenderMode.ScreenSpaceCamera && uiCamera == null)
            {
                view.SetVisible(false);
                return;
            }

            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(parent, screen, uiCamera, out Vector3 position))
            {
                if (!rect.position.Equals(position)) rect.position = position;
                view.SetVisible(true);
            }
            else
            {
                view.SetVisible(false);
            }
        }

        protected virtual void OnDisable()
        {
            ChangeSelection(null);
            if (view != null)
            {
                view.Clear();
            }
        }
    }
}
