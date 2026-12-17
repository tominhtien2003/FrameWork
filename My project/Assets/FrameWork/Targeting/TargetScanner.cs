using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    public enum TargetScanPhysics { Physics3D, Physics2D }
    public enum TargetTagSource { Target, Collider }

    public readonly struct TargetScanHit
    {
        public Transform Target { get; }
        public ScanTarget Marker { get; }
        public Vector3 AimPosition { get; }
        public float SqrDistance { get; }

        internal TargetScanHit(Transform target, ScanTarget marker, Vector3 aimPosition, float sqrDistance)
        {
            Target = target;
            Marker = marker;
            AimPosition = aimPosition;
            SqrDistance = sqrDistance;
        }
    }

    /// <summary>Caller-driven, non-allocating target queries after warmup.</summary>
    [AddComponentMenu("FrameWork/Targeting/Target Scanner")]
    [DisallowMultipleComponent]
    public sealed class TargetScanner : MonoBehaviour
    {
        [SerializeField, Tooltip("Chọn hệ collider cần quét. 2D bỏ qua trục Z.")]
        private TargetScanPhysics physicsMode;
        [SerializeField, Tooltip("Tâm và hướng quét. Để trống dùng Transform của scanner.")]
        private Transform origin;
        [SerializeField, Tooltip("Bỏ qua collider trên object này và các object con. Để trống dùng object gắn scanner.")]
        private Transform selfRoot;
        [SerializeField, Min(0f), Tooltip("Bán kính tìm kiếm theo đơn vị world.")]
        private float radius = 10f;
        [SerializeField, Tooltip("Layer của collider, dùng để lọc ngay trong truy vấn physics.")]
        private LayerMask targetLayers = -1;
        [SerializeField, Tooltip("Bật để quét cả collider dạng trigger.")]
        private bool includeTriggers;
        [SerializeField, Tooltip("Tag đã khai báo trong Unity. Để trống để bỏ qua bộ lọc tag.")]
        private string requiredTag;
        [SerializeField, Tooltip("Kiểm tra tag trên mục tiêu đã xác định hoặc trên collider tìm thấy.")]
        private TargetTagSource tagSource;
        [SerializeField, Tooltip("Chỉ nhận object có Scan Target. Bật khi muốn quản lý mục tiêu qua marker.")]
        private bool requireMarker;
        [SerializeField, Range(0f, 360f), Tooltip("Góc nhìn. 360 quét mọi hướng. Dùng trục Forward cho 3D, Right cho 2D.")]
        private float viewAngle = 360f;
        [SerializeField, Tooltip("Chỉ chọn layer vật cản. Để trống nếu không kiểm tra tầm nhìn.")]
        private LayerMask obstacleLayers;
        [SerializeField, Min(0f), Tooltip("Khi dùng Scan, mục tiêu mới phải gần hơn ít nhất chừng này mới được chọn.")]
        private float switchDistanceAdvantage = 0.5f;
        [SerializeField, Min(1), Tooltip("Số collider tối đa mỗi lượt quét. Tăng nếu Physics Buffer Full thường xuyên bật.")]
        private int bufferCapacity = 32;

        private Collider[] hits3D;
        private Collider2D[] hits2D;
        private RaycastHit2D[] sightHit2D;
        private HashSet<Transform> seen;
        private ContactFilter2D obstacleFilter2D;
        private Transform ignoredRoot;
        private Vector3 scanOrigin;
        private Vector3 forward;
        private float cosHalfAngle;
        private float radiusSquared;
        private int hitCount;
        private bool use2D;
        private bool scanning;
        private int teamMask = -1;

        public Transform CurrentTarget { get; private set; }
        public bool PhysicsBufferFull { get; private set; }

        /// <summary>World-space scan radius. Zero disables scanning.</summary>
        public float Radius
        {
            get => radius;
            set => radius = IsValidRadius(value) ? value : 0f;
        }

        /// <summary>Bitmask of accepted ScanTarget teams. -1 disables team filtering.</summary>
        public int TeamMask { get => teamMask; set => teamMask = value; }

        private void Awake() => Warmup();
        private void OnDisable() => Clear();

        public void Warmup()
        {
            int capacity = Mathf.Max(1, bufferCapacity);
            if (physicsMode == TargetScanPhysics.Physics2D)
            {
                hits2D ??= new Collider2D[capacity];
                if (obstacleLayers.value != 0) sightHit2D ??= new RaycastHit2D[1];
            }
            else hits3D ??= new Collider[capacity];

            seen ??= new HashSet<Transform>(capacity);
        }

        public void Clear()
        {
            CurrentTarget = null;
            PhysicsBufferFull = false;
        }

        private static readonly Func<TargetScanHit, float> PriorityScore = HighestPriority;
        public static float HighestPriority(TargetScanHit hit) => hit.Marker != null ? hit.Marker.Priority : 0;
        public static float LowestHealth(TargetScanHit hit) => hit.Marker != null ? -hit.Marker.HealthFraction : float.NaN;

        /// <summary>Highest finite score wins. Ties favor the nearer candidate. Does not change CurrentTarget.</summary>
        public bool TryFindBest(Func<TargetScanHit, float> score, out TargetScanHit best,
            Predicate<TargetScanHit> filter = null)
        {
            if (score == null) throw new ArgumentNullException(nameof(score));
            best = default;
            if (!BeginScan()) return false;
            bool priority = score == PriorityScore;
            double highest = double.NegativeInfinity;
            try
            {
                for (int i = 0; i < hitCount; i++)
                {
                    if (!TryCandidate(i, false, out var hit, out Component _) || !PassesSight(hit)) continue;
                    if (filter != null && !filter(hit)) continue;
                    double value = priority ? (double)(hit.Marker != null ? hit.Marker.Priority : 0) : score(hit);
                    if (double.IsNaN(value) || double.IsInfinity(value) || hit.Target == null) continue;
                    if (value < highest || value == highest && hit.SqrDistance >= best.SqrDistance) continue;
                    best = hit;
                    highest = value;
                }
                return best.Target != null;
            }
            finally { EndScan(); }
        }

        public bool TryFindNearest(out TargetScanHit hit, Predicate<TargetScanHit> filter = null)
            => FindNearest(false, null, filter, out hit, out Component _);

        public bool TryFindNearest<T>(out T component, Predicate<TargetScanHit> filter = null) where T : Component
            => FindNearest(true, null, filter, out _, out component);

        public bool Scan(Predicate<TargetScanHit> filter = null)
        {
            bool found = FindNearest(false, CurrentTarget, filter, out TargetScanHit hit, out Component _);
            CurrentTarget = found && isActiveAndEnabled ? hit.Target : null;
            return CurrentTarget != null;
        }

        public bool Scan<T>(out T component, Predicate<TargetScanHit> filter = null) where T : Component
        {
            bool found = FindNearest(true, CurrentTarget, filter, out TargetScanHit hit, out component);
            CurrentTarget = found && isActiveAndEnabled ? hit.Target : null;
            if (CurrentTarget != null) return true;
            component = null;
            return false;
        }

        /// <summary>Writes unique, unsorted results into a caller-provided buffer.</summary>
        public int ScanNonAlloc(TargetScanHit[] results, out bool truncated, Predicate<TargetScanHit> filter = null)
        {
            if (results == null) throw new ArgumentNullException(nameof(results));
            truncated = false;
            if (!BeginScan()) return 0;

            int written = 0;
            try
            {
                truncated = PhysicsBufferFull;
                for (int i = 0; i < hitCount; i++)
                {
                    if (!TryCandidate(i, false, out TargetScanHit hit, out Component _) || !PassesSight(hit)) continue;
                    if (filter != null && !filter(hit)) continue;
                    if (written == results.Length)
                    {
                        truncated = true;
                        break;
                    }
                    results[written++] = hit;
                }
                return written;
            }
            finally { EndScan(); }
        }

        private bool FindNearest<T>(bool requireComponent, Transform preferred, Predicate<TargetScanHit> filter,
            out TargetScanHit best, out T component) where T : Component
        {
            best = default;
            component = null;
            if (!BeginScan()) return false;

            TargetScanHit retained = default;
            T retainedComponent = null;
            try
            {
                for (int i = 0; i < hitCount; i++)
                {
                    if (!TryCandidate(i, requireComponent, out TargetScanHit candidate, out T candidateComponent)) continue;
                    bool isPreferred = preferred != null && candidate.Target == preferred;
                    bool isNearer = best.Target == null || candidate.SqrDistance < best.SqrDistance;
                    if ((!isPreferred && !isNearer) || !PassesSight(candidate)) continue;
                    if (filter != null && !filter(candidate)) continue;

                    if (isPreferred)
                    {
                        retained = candidate;
                        retainedComponent = candidateComponent;
                    }

                    if (isNearer)
                    {
                        best = candidate;
                        component = candidateComponent;
                    }
                }

                if (retained.Target != null && (best.Target == null ||
                    Mathf.Sqrt(retained.SqrDistance) - Mathf.Sqrt(best.SqrDistance) <= Mathf.Max(0f, switchDistanceAdvantage)))
                {
                    best = retained;
                    component = retainedComponent;
                }
                if (best.Target != null) return true;
                best = default;
                component = null;
                return false;
            }
            finally { EndScan(); }
        }

        private bool BeginScan()
        {
            if (scanning) throw new InvalidOperationException("Cannot scan recursively on the same TargetScanner.");
            PhysicsBufferFull = false;
            if (!isActiveAndEnabled || !IsValidRadius(radius)) return false;

            Warmup();
            use2D = physicsMode == TargetScanPhysics.Physics2D;
            Transform reference = origin != null ? origin : transform;
            ignoredRoot = selfRoot != null ? selfRoot : transform;
            scanOrigin = reference.position;
            cosHalfAngle = viewAngle < 360f
                ? Mathf.Cos(Mathf.Clamp(viewAngle, 0f, 360f) * Mathf.Deg2Rad * 0.5f)
                : -1f;
            if (cosHalfAngle > -1f)
            {
                forward = use2D ? reference.right : reference.forward;
                if (use2D) forward.z = 0f;
                forward.Normalize();
            }
            radiusSquared = radius * radius;
            if (use2D)
            {
                var filter = new ContactFilter2D { useTriggers = includeTriggers };
                filter.SetLayerMask(targetLayers);
                obstacleFilter2D = new ContactFilter2D { useTriggers = false };
                obstacleFilter2D.SetLayerMask(obstacleLayers);
                hitCount = Physics2D.OverlapCircle(scanOrigin, radius, filter, hits2D);
                PhysicsBufferFull = hitCount == hits2D.Length;
            }
            else
            {
                hitCount = Physics.OverlapSphereNonAlloc(scanOrigin, radius, hits3D, targetLayers,
                    includeTriggers ? QueryTriggerInteraction.Collide : QueryTriggerInteraction.Ignore);
                PhysicsBufferFull = hitCount == hits3D.Length;
            }

            scanning = true;
            return true;
        }

        private void EndScan()
        {
            seen.Clear();
            if (use2D) Array.Clear(hits2D, 0, hitCount);
            else Array.Clear(hits3D, 0, hitCount);
            ignoredRoot = null;
            scanning = false;
        }

        private bool TryCandidate<T>(int index, bool requireComponent, out TargetScanHit hit, out T component)
            where T : Component
        {
            hit = default;
            component = null;
            Component collider;
            if (use2D)
            {
                Collider2D value = hits2D[index];
                if (value == null) return false;
                collider = value;
            }
            else
            {
                Collider value = hits3D[index];
                if (value == null) return false;
                collider = value;
            }

            Transform colliderTransform = collider.transform;
            if (colliderTransform == ignoredRoot || colliderTransform.IsChildOf(ignoredRoot)) return false;
            ScanTarget marker = collider.GetComponentInParent<ScanTarget>();
            if (marker != null && !marker.IsTargetable) return false;
            if ((requireMarker || teamMask != -1) && marker == null) return false;
            if (teamMask != -1 && (teamMask & (1 << marker.Team)) == 0) return false;

            if (requireComponent)
            {
                component = collider.GetComponentInParent<T>();
                if (component == null) return false;
            }

            Component body = null;
            if (marker == null && component == null)
                body = use2D ? (Component)hits2D[index].attachedRigidbody : hits3D[index].attachedRigidbody;
            Transform target = marker != null ? marker.transform : component != null ? component.transform :
                body != null ? body.transform : colliderTransform;
            if (target == ignoredRoot) return false;
            if (!string.IsNullOrEmpty(requiredTag))
            {
                Transform tagged = tagSource == TargetTagSource.Collider ? colliderTransform : target;
                if (!tagged.CompareTag(requiredTag)) return false;
            }
            if (!seen.Add(target)) return false;

            Vector3 aim = marker != null ? marker.AimPosition : target.position;
            Vector3 delta = aim - scanOrigin;
            if (use2D) delta.z = 0f;
            float distance = delta.sqrMagnitude;
            if (!(distance <= radiusSquared)) return false;
            if (cosHalfAngle > -1f && distance > 0f &&
                Vector3.Dot(forward, delta) < Mathf.Sqrt(distance) * cosHalfAngle) return false;

            hit = new TargetScanHit(target, marker, aim, distance);
            return true;
        }

        private bool PassesSight(TargetScanHit hit)
        {
            if (obstacleLayers.value == 0 || hit.SqrDistance <= 0f) return true;
            if (use2D) return Physics2D.Linecast(scanOrigin, hit.AimPosition, obstacleFilter2D, sightHit2D) == 0;

            float distance = Mathf.Sqrt(hit.SqrDistance);
            Vector3 direction = (hit.AimPosition - scanOrigin) / distance;
            return !Physics.Raycast(scanOrigin, direction, distance, obstacleLayers, QueryTriggerInteraction.Ignore);
        }

        private static bool IsValidRadius(float value) => value > 0f && !float.IsInfinity(value);

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!IsValidRadius(radius)) return;

            Vector3 center = (origin != null ? origin : transform).position;
            if (physicsMode == TargetScanPhysics.Physics2D)
            {
                using (new UnityEditor.Handles.DrawingScope(Color.cyan))
                    UnityEditor.Handles.DrawWireDisc(center, Vector3.forward, radius);
                return;
            }

            Color previousColor = Gizmos.color;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(center, radius);
            Gizmos.color = previousColor;
        }
#endif
    }
}
