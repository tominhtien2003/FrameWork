using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace FrameWork.Installer
{
    public static partial class Hub
    {
        public sealed class Entry
        {
            public string name, action, path;
            public Type type;
            public UnityEngine.Object existing;
            public bool config;
        }

        public static string Decide(int compatible, int ambiguous, bool creatable) =>
            ambiguous > 0 || compatible > 1 ? "Conflict" : compatible == 1 ? "Reuse" : creatable ? "Create" : "Missing";

        public static Entry[] Plan()
        {
            var components = Components().ToArray();
            var paths = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") || p.StartsWith(Root + "/")).ToArray();
            var result = new List<Entry>();
            void Add(string name, string assembly, string template = null, bool config = false, bool automatic = true)
            {
                var type = Type.GetType("FrameWork." + name + ", " + assembly);
                if (type == null) return;
                var found = config
                    ? AssetDatabase.FindAssets("t:" + name, new[] { "Assets" })
                        .Select(AssetDatabase.GUIDToAssetPath).Where(p => !p.StartsWith(Root + "/"))
                        .Select(p => AssetDatabase.LoadAssetAtPath(p, type)).Where(o => o).ToArray()
                    : components.Where(c => type.IsInstanceOfType(c)).Cast<UnityEngine.Object>().ToArray();
                int ambiguous = config ? 0 : components.Count(c => c.GetType().Name == name && !type.IsInstanceOfType(c));
                string path = null;
                if (template != null && found.Length == 0)
                {
                    var candidates = paths.Where(p => p.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)
                        && (!p.StartsWith(Root + "/") || p.EndsWith("/" + template + ".prefab")))
                        .Where(p => AssetDatabase.LoadAssetAtPath<GameObject>(p)?.GetComponent(type) != null)
                        .OrderBy(p => p.StartsWith(Root + "/")).ToArray();
                    if (candidates.Count(p => !p.StartsWith(Root + "/")) > 1) ambiguous++;
                    path = candidates.FirstOrDefault();
                }
                result.Add(new Entry { name = name, type = type, path = path, config = config,
                    existing = found.FirstOrDefault(), action = Decide(found.Length, ambiguous, automatic && (template == null || path != null)) });
            }
            Add("GameBootstrap", "FrameWork.Core");
            Add("PoolManager", "FrameWork.Core");
            Add("AudioManager", "FrameWork", "AudioManager");
            Add("IndicatorManager", "FrameWork", "IndicatorSystem");
            Add("GameConfig", "FrameWork.Foundation", config:true);
            foreach (var name in new[] { "DailyLoginConfig", "DailyTaskConfig", "LocalizationTable" })
                Add(name, "FrameWork", config:true);
            foreach (var type in new[] { typeof(Camera), typeof(AudioListener), Type.GetType("UnityEngine.Canvas, UnityEngine.UIModule"),
                Type.GetType("UnityEngine.EventSystems.EventSystem, UnityEngine.UI") })
            {
                if (type == null) continue;
                var found = components.Where(c => type.IsInstanceOfType(c)).ToArray();
                result.Add(new Entry { name = type.Name, type = type, existing = found.FirstOrDefault(),
                    action = Decide(found.Length, 0, false) });
            }
            return result.ToArray();
        }
    }
}
