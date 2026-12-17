using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

#if UNITY_6000_6_OR_NEWER
using SessionId = UnityEngine.EntityId;
#else
using SessionId = System.Int32;
#endif

namespace FrameWork.Editor
{
    /// <summary>Lưu màu Editor riêng từng collider; không thêm component vào scene hoặc bản build.</summary>
    [InitializeOnLoad]
    [FilePath("UserSettings/FrameWorkColliderColors.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class ColliderColorStore : ScriptableSingleton<ColliderColorStore>
    {
        [Serializable]
        private sealed class Entry
        {
            public SessionId InstanceId;
            public string Session;
            public string GlobalId;
            public Color Color;
            public bool HasSeeThrough;
            public bool SeeThrough;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();
        private readonly Dictionary<SessionId, Entry> cache = new Dictionary<SessionId, Entry>();
        private readonly HashSet<SessionId> missing = new HashSet<SessionId>();
        private static ColliderColorStore loaded;
        private static string session;

        private static string Session
        {
            get
            {
                if (!string.IsNullOrEmpty(session)) return session;
                session = SessionState.GetString("FrameWork.ColliderColors.Session", "");
                if (string.IsNullOrEmpty(session))
                {
                    session = Guid.NewGuid().ToString("N");
                    SessionState.SetString("FrameWork.ColliderColors.Session", session);
                }
                return session;
            }
        }

#if UNITY_6000_6_OR_NEWER
        private static SessionId Key(Component component) => component.GetEntityId();
        private static Component Owner(Entry entry) => entry.Session == Session ? EditorUtility.EntityIdToObject(entry.InstanceId) as Component : null;
#else
        private static SessionId Key(Component component) => component.GetInstanceID();
        private static Component Owner(Entry entry) => entry.Session == Session ? EditorUtility.InstanceIDToObject(entry.InstanceId) as Component : null;
#endif

        static ColliderColorStore()
        {
            Undo.undoRedoPerformed += () => { if (loaded != null) loaded.Persist(); };
            EditorSceneManager.sceneSaved += _ => { if (loaded != null) loaded.Persist(); };
            EditorApplication.playModeStateChanged += _ => { if (loaded != null) loaded.ClearCache(); };
        }

        private void OnEnable() { loaded = this; ClearCache(); }
        private void ClearCache() { cache.Clear(); missing.Clear(); }

        private static string Id(Component component)
        {
            if (component == null || string.IsNullOrEmpty(component.gameObject.scene.path)) return "";
            var id = GlobalObjectId.GetGlobalObjectIdSlow(component);
            return id.targetObjectId == 0 ? "" : id.ToString();
        }

        internal bool TryGet(Component component, out Color color)
        {
            var entry = FindEntry(component);
            color = entry != null ? entry.Color : default;
            return entry != null;
        }

        internal bool SeeThroughFor(Component component, bool fallback)
        {
            var entry = FindEntry(component);
            // Dữ liệu màu từ phiên bản cũ tiếp tục dùng thiết lập mặc định của Viewer.
            return entry != null && entry.HasSeeThrough ? entry.SeeThrough : fallback;
        }

        private Entry FindEntry(Component component)
        {
            if (component == null) return null;
            var key = Key(component);
            if (cache.TryGetValue(key, out var cached)) return cached;
            if (missing.Contains(key)) return null;
            var entry = entries.Find(item => item.Session == Session && item.InstanceId == key);
            if (entry == null)
            {
                string id = Id(component);
                if (!string.IsNullOrEmpty(id)) entry = entries.Find(item => item.GlobalId == id);
            }
            if (entry == null) { missing.Add(key); return null; }
            if (!EditorApplication.isPlaying) { entry.InstanceId = key; entry.Session = Session; }
            cache[key] = entry; return entry;
        }

        internal void Apply(IEnumerable<Component> targets, Color color, bool reset, bool? seeThrough = null)
        {
            var valid = targets.Where(item => item is Collider || item is Collider2D).Distinct().ToArray();
            if (valid.Length == 0) return;
            Undo.RegisterCompleteObjectUndo(this, reset ? "Xóa hiển thị riêng của collider" : "Đổi hiển thị collider");
            foreach (var component in valid)
            {
                string id = Id(component);
                entries.RemoveAll(item => item.Session == Session && item.InstanceId == Key(component) || !string.IsNullOrEmpty(id) && item.GlobalId == id);
                if (!reset) entries.Add(new Entry { InstanceId = Key(component), Session = Session, GlobalId = id, Color = color,
                    HasSeeThrough = seeThrough.HasValue, SeeThrough = seeThrough.GetValueOrDefault() });
            }
            Persist();
        }

        internal void Persist()
        {
            foreach (var entry in entries)
                // Không ghi đè ID của scene đã lưu bằng trạng thái object được tạo trong Play Mode.
                if (!EditorApplication.isPlaying)
                if (Owner(entry) != null)
                {
                    string id = Id(Owner(entry));
                    if (!string.IsNullOrEmpty(id)) entry.GlobalId = id;
                }
            entries.RemoveAll(item => Owner(item) == null && string.IsNullOrEmpty(item.GlobalId));
            ClearCache(); Save(true);
            SceneView.RepaintAll();
        }

        internal static Component[] Targets(Scene scene, UnityEngine.Object[] selection, bool byLayer, int layers, bool children,
            bool threeD, bool twoD)
        {
            IEnumerable<GameObject> objects;
            if (byLayer) objects = ToolEditorUtility.SceneObjects(scene, true).Where(item => (layers & (1 << item.layer)) != 0);
            else
            {
                var roots = selection.Select(item => item is GameObject go ? go : item is Component component ? component.gameObject : null)
                    .Where(item => item != null && item.scene == scene).Distinct();
                objects = children ? roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true)).Select(item => item.gameObject) : roots;
            }
            return objects.Distinct().SelectMany(item => item.GetComponents<Component>())
                .Where(item => threeD && item is Collider || twoD && item is Collider2D).Distinct().ToArray();
        }
    }
}
