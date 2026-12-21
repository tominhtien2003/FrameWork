using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace FrameWork
{
    /// <summary>Tracks world locations on an axis-aligned screen-space Canvas.</summary>
    [RequireComponent(typeof(RectTransform)), DisallowMultipleComponent]
    public sealed class ArrowIndicator : MonoBehaviour
    {
        [System.Serializable]
        private sealed class StyledTarget
        {
            public Transform target;
            public IndicatorTarget anchor;
            public Sprite icon;
            public Color color = Color.white;
        }

        [SerializeField] private ArrowMarkerView markerPrefab;
        [SerializeField] private StyledTarget[] styledTargets;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Transform distanceOrigin;
        [SerializeField] private Transform[] initialTargets;
        [SerializeField] private bool useSafeArea = true;
        [SerializeField] private Vector2 padding = new Vector2(16, 16);
        [SerializeField] private Color tint = new Color(1f, .79f, .24f);
        [SerializeField, Min(1)] private float farDistance = 100f;
        [SerializeField, Range(.25f, 1)] private float farScale = .75f;
        [SerializeField, Range(0, 1)] private float farAlpha = .7f;
        [SerializeField] private bool showDistance = true;

        private sealed class Entry
        {
            public Transform Target;
            public IndicatorTarget Anchor;
            public RectTransform Root;
            public ArrowGlyph Glyph;
            public Image Icon;
            public Color? Tint;
            public TextMeshProUGUI Label;
            public Rect Bounds;
            public bool Rendered, LastArrow, LastIcon;
            public Vector2 LastPosition, LastOffset;
            public float LastScale, LastAlpha, LastAngle;
            public Color LastColor;
            public int Meters, Extra, LastMeters = -1, LastExtra = -1;
        }

        private readonly List<Entry> entries = new List<Entry>();
        // Winners only, in registration order. Capacity grows during registration.
        private readonly List<Entry> leaders = new List<Entry>();
        private readonly Stack<Entry> spare = new Stack<Entry>();
        private Canvas canvas;
        public Camera WorldCamera { get => worldCamera; set => worldCamera = value; }
        public int Count => entries.Count;

        private void Awake()
        {
            if (styledTargets != null)
                foreach (var item in styledTargets)
                    if (item != null) Track(item.target, item.anchor, item.icon, item.color);
            if (initialTargets == null) return;
            foreach (var target in initialTargets) Track(target);
        }

        public bool Track(Transform target) => Track(target, null);

        public bool Track(Transform target, IndicatorTarget anchor) => Register(target, anchor, null, null);

        public bool Track(Transform target, Sprite icon, Color color) => Register(target, null, icon, color);

        public bool Track(Transform target, IndicatorTarget anchor, Sprite icon, Color color)
            => Register(target, anchor, icon, color);

        public bool SetStyle(Transform target, Sprite icon, Color color)
        {
            if (!target) return false;
            foreach (var item in entries)
            {
                if (item.Target != target) continue;
                ApplyStyle(item, icon, color);
                return true;
            }
            return false;
        }

        private static void ApplyStyle(Entry item, Sprite icon, Color? color)
        {
            item.Rendered = false;
            item.Tint = color;
            item.Icon.sprite = icon;
            item.Icon.enabled = icon != null;
        }

        private bool Register(Transform target, IndicatorTarget anchor, Sprite icon, Color? color)
        {
            if (!target) return false;
            foreach (var item in entries)
                if (item.Target == target) return false;

            var entry = spare.Count > 0 ? spare.Pop() : Create();
            entry.Target = target;
            entry.Anchor = anchor;
            ApplyStyle(entry, icon, color);
            entries.Add(entry);
            if (leaders.Capacity < entries.Count) leaders.Capacity = entries.Capacity;
            return true;
        }

        public bool Untrack(Transform target)
        {
            for (int i = 0; i < entries.Count; ++i)
                if (entries[i].Target == target)
                {
                    Release(i);
                    return true;
                }
            return false;
        }

        private void Release(int index)
        {
            Entry item = entries[index];
            entries.RemoveAt(index);
            item.Target = null;
            item.Anchor = null;
            if (item.Root) item.Root.gameObject.SetActive(false);
            ApplyStyle(item, null, null);
            spare.Push(item);
        }

        public void Clear()
        {
            while (entries.Count > 0) Release(entries.Count - 1);
        }

        private void OnTransformParentChanged() => canvas = null;
        private void OnDisable() => HideAll();

        private void HideAll()
        {
            foreach (var entry in entries)
                if (entry.Root && entry.Root.gameObject.activeSelf) entry.Root.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (transform == null) return;
            Clear();
            while (spare.Count > 0)
            {
                var root = spare.Pop().Root;
                if (!root) continue;
                if (Application.isPlaying) Destroy(root.gameObject);
                else DestroyImmediate(root.gameObject);
            }
        }

        private void LateUpdate() => Refresh();

        public void Refresh()
        {
            for (int i = entries.Count - 1; i >= 0; --i)
                if (!entries[i].Target) Release(i);
            if (entries.Count == 0) return;
            if (!canvas) canvas = GetComponentInParent<Canvas>();
            Camera cam = worldCamera ? worldCamera : Camera.main;
            var panel = (RectTransform)transform;
            if (!isActiveAndEnabled || !cam || !canvas || !GetArea(panel, cam, out Rect area, out Camera ui))
            {
                HideAll();
                return;
            }

            Vector3 origin = distanceOrigin ? distanceOrigin.position : cam.transform.position;
            leaders.Clear();
            float near = cam.nearClipPlane;
            for (int i = 0; i < entries.Count; ++i)
            {
                Entry item = entries[i];
                item.Extra = 0;
                bool visible = item.Target.gameObject.activeInHierarchy && Place(item, panel, cam, ui, area, origin, near);
                if (visible) leaders.Add(item);
                if (item.Root.gameObject.activeSelf != visible) item.Root.gameObject.SetActive(visible);
            }

            foreach (var item in leaders)
            {
                int meters = showDistance ? item.Meters : -1;
                if (item.LastMeters == meters && item.LastExtra == item.Extra) continue;
                item.LastMeters = meters;
                item.LastExtra = item.Extra;
                if (showDistance)
                    item.Label.SetText(item.Extra > 0 ? "{0}m +{1}" : "{0}m", (float)meters, item.Extra);
                else if (item.Extra > 0) item.Label.SetText("+{0}", item.Extra);
                else item.Label.text = string.Empty;
            }
            leaders.Clear();
        }

        private bool GetArea(RectTransform panel, Camera cam, out Rect area, out Camera ui)
        {
            Canvas root = canvas.rootCanvas;
            ui = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            Rect screen = cam.pixelRect;
            if (useSafeArea) screen = Intersection(screen, Screen.safeArea);
            area = panel.rect;
            if (screen.width <= 0 || screen.height <= 0 ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(panel, screen.min, ui, out Vector2 min) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(panel, screen.max, ui, out Vector2 max))
                return false;
            area = Intersection(area, Rect.MinMaxRect(min.x, min.y, max.x, max.y));
            area.min += Vector2.Max(Vector2.zero, padding);
            area.max -= Vector2.Max(Vector2.zero, padding);
            return area.width > 0 && area.height > 0;
        }

        private static Rect Intersection(Rect a, Rect b) => Rect.MinMaxRect(
            Mathf.Max(a.xMin, b.xMin), Mathf.Max(a.yMin, b.yMin),
            Mathf.Min(a.xMax, b.xMax), Mathf.Min(a.yMax, b.yMax));

        private bool Place(Entry item, RectTransform panel, Camera cam, Camera ui, Rect area, Vector3 origin, float near)
        {
            Vector3 world = item.Anchor ? item.Anchor.WorldPosition : item.Target.position;
            Vector3 screen = cam.WorldToScreenPoint(world);
            bool behind = screen.z <= 0f;
            Vector2 pixel = screen;
            if (behind && !cam.orthographic) pixel = cam.pixelRect.center * 2f - pixel;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(panel, pixel, ui, out Vector2 point))
                return false;

            float distance = Vector3.Distance(origin, world);
            item.Meters = Mathf.RoundToInt(distance);
            float t = Mathf.Clamp01(distance / Mathf.Max(1f, farDistance));
            float scale = Mathf.Lerp(1, farScale, t);
            Vector2 half = item.Root.sizeDelta * (.5f * scale);
            if (area.width <= 2 * half.x || area.height <= 2 * half.y) return false;
            bool arrow = behind || screen.z < near || !area.Contains(point);
            Vector2 radius = area.size * .5f - half;
            Vector2 delta = point - area.center;
            float angle = 0;
            if (arrow)
            {
                if (delta.sqrMagnitude < .0001f) delta = Vector2.down;
                delta /= Mathf.Max(Mathf.Abs(delta.x) / radius.x, Mathf.Abs(delta.y) / radius.y);
            }
            else delta = Vector2.Max(-radius, Vector2.Min(radius, delta));

            Vector2 position = area.center + delta;
            item.Bounds = new Rect(position - half, 2f * half);
            // Resolve grouping before mutating any UI. Hidden markers don't dirty the Canvas.
            for (int j = 0; j < leaders.Count; j++)
            {
                Entry other = leaders[j];
                if (!other.Bounds.Overlaps(item.Bounds)) continue;
                ++other.Extra;
                return false;
            }

            bool hasIcon = item.Icon.sprite != null;
            bool dirty = !item.Rendered;
            if (dirty || !item.LastPosition.Equals(position)) item.Root.localPosition = item.LastPosition = position;
            if (dirty || item.LastScale != scale)
            {
                item.Root.localScale = Vector3.one * scale;
                item.LastScale = scale;
            }
            if (dirty || item.LastIcon != hasIcon || item.LastArrow != arrow)
            {
                item.Icon.enabled = hasIcon;
                item.Glyph.enabled = arrow || !hasIcon;
                item.Glyph.SetArrow(arrow);
                item.Glyph.rectTransform.localScale = Vector3.one * (hasIcon ? .58f : 1f);
                item.LastIcon = hasIcon;
                item.LastArrow = arrow;
            }
            // Keep the icon upright. Only the pointer orbits the icon.
            Vector2 center = item.Icon.rectTransform.anchoredPosition;
            Vector2 offset = hasIcon && arrow ? delta.normalized * 29f : Vector2.zero;
            Vector2 glyphPosition = center + offset;
            if (dirty || !item.LastOffset.Equals(glyphPosition))
                item.Glyph.rectTransform.anchoredPosition = item.LastOffset = glyphPosition;
            if (arrow) angle = Mathf.Atan2(-delta.x, delta.y) * Mathf.Rad2Deg;
            if (dirty || item.LastAngle != angle)
            {
                item.Glyph.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
                item.LastAngle = angle;
            }
            float alpha = Mathf.Lerp(1, farAlpha, t);
            Color color = item.Tint ?? tint;
            color.a *= alpha;
            if (dirty || !item.LastColor.Equals(color))
            {
                item.Glyph.color = item.Icon.color = color;
                item.LastColor = color;
            }
            if (dirty || item.LastAlpha != alpha)
            {
                item.Label.color = new Color(1, 1, 1, alpha);
                item.LastAlpha = alpha;
            }
            item.Rendered = true;
            return true;
        }

        private Entry Create()
        {
            if (markerPrefab && markerPrefab.Direction && markerPrefab.Icon && markerPrefab.Distance)
            {
                var view = Instantiate(markerPrefab, transform, false);
                view.gameObject.SetActive(false);
                return new Entry { Root = (RectTransform)view.transform, Glyph = view.Direction,
                    Icon = view.Icon, Label = view.Distance };
            }

            var root = Child(transform, "Arrow Marker", new Vector2(108, 116), 0);
            root.gameObject.SetActive(false);
            var glyph = Child(root, "Direction", new Vector2(28, 28), 11).gameObject.AddComponent<ArrowGlyph>();
            glyph.raycastTarget = false;
            var icon = Child(root, "Icon", new Vector2(34, 34), 11).gameObject.AddComponent<Image>();
            icon.raycastTarget = false;
            icon.preserveAspect = true;
            var label = Child(root, "Distance", new Vector2(108, 24), -45).gameObject.AddComponent<TextMeshProUGUI>();
            label.raycastTarget = false;
            label.fontSize = 17;
            label.enableAutoSizing = true;
            label.fontSizeMin = 9;
            label.fontSizeMax = 17;
            label.alignment = TextAlignmentOptions.Center;
            label.text = string.Empty;
            return new Entry { Root = root, Glyph = glyph, Icon = icon, Label = label };
        }

        private static RectTransform Child(Transform parent, string name, Vector2 size, float y)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2(0, y);
            return rect;
        }
    }
}
