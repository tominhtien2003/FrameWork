using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace FrameWork.Installer
{
    public static partial class Hub
    {
        public sealed class Fix
        {
            public Component owner;
            public string field;
            public UnityEngine.Object value;
            public override string ToString() => owner.name + "." + field + " → " + value.name;
        }

        public static IEnumerable<Fix> Repairs() => Repairs(Components().ToArray(), null);

        static IEnumerable<Fix> Repairs(Component[] all, Entry[] plan)
        {
            foreach (var c in all)
            {
                string type = c.GetType().FullName;
                if (type != "FrameWork.IndicatorManager" && type != "FrameWork.DailyTaskManager" &&
                    type != "FrameWork.DailyLoginManager") continue;
                if (c.GetType().Assembly.GetName().Name != "FrameWork") continue;
                using var so = new SerializedObject(c);
                if (type == "FrameWork.IndicatorManager")
                {
                    var candidates = all.OfType<Camera>().Where(cam => cam.gameObject.scene == c.gameObject.scene && cam.isActiveAndEnabled).ToArray();
                    if (candidates.Length == 1 && Empty(so, "worldCamera"))
                        yield return new Fix { owner = c, field = "worldCamera", value = candidates[0] };
                }
                if (type == "FrameWork.DailyTaskManager" || type == "FrameWork.DailyLoginManager")
                {
                    if (!Empty(so, "config")) continue;
                    var config = type.Replace("Manager","Config").Split('.').Last();
                    plan ??= Plan(all, null);
                    var match = plan.FirstOrDefault(e => e.name == config && e.action == "Reuse");
                    if (match != null)
                        yield return new Fix { owner = c, field = "config", value = match.existing };
                }
            }
        }

        static bool HasId(SerializedProperty property)
        {
#if UNITY_6000_6_OR_NEWER
            return property.objectReferenceEntityIdValue != default;
#else
            return property.objectReferenceInstanceIDValue != 0;
#endif
        }

        static bool Empty(SerializedObject so, string field)
        {
            var prop = so.FindProperty(field);
            return prop != null && prop.objectReferenceValue == null && !HasId(prop);
        }

        public static string[] RewardIssues(IEnumerable<Component> components)
        {
            var issues = new List<string>();
            var owners = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var component in components)
            {
                if (!component) continue;
                string type = component.GetType().FullName;
                bool wheel = type == "FrameWork.PopupWheelLuckySimple";
                if (!wheel && type != "FrameWork.DailyLoginManager" && type != "FrameWork.DailyTaskManager") continue;
                string owner = component.gameObject.scene.path + "/" +
                    AnimationUtility.CalculateTransformPath(component.transform, null) + " (" + type + ")";
                using var source = new SerializedObject(component);
                var config = source.FindProperty("config")?.objectReferenceValue;
                if (!config)
                {
                    issues.Add("Missing config " + owner);
                    continue;
                }
                using var data = new SerializedObject(config);
                string key = data.FindProperty("SaveKey")?.stringValue;
                if (string.IsNullOrWhiteSpace(key))
                {
                    issues.Add("Empty SaveKey " + owner);
                    continue;
                }
                void Reserve(string name)
                {
                    if (owners.TryGetValue(name, out string first))
                        issues.Add($"SaveKey '{name}' conflict: {first} / {owner}");
                    else owners.Add(name, owner);
                }
                Reserve(key);
                Reserve(key + ".pending");
                Reserve(key + ".sequence");
                if (wheel)
                {
                    Reserve(key + ".day");
                    Reserve(key + ".used");
                }
            }
            return issues.ToArray();
        }

        public static string[] Health() => Health(false);

        static string[] Health(bool includeRepairs)
        {
            var components = Components().ToArray();
            var scan = Scan(components);
            var plan = Plan(components, scan.prefabs);
            var issues = Dependencies(scan).ToList();
            issues.AddRange(RewardIssues(components));
            foreach (var e in plan.Where(e => e.action == "Conflict")) issues.Add("Conflict " + e.name);
            foreach (var c in components)
            {
                if (c is Transform && GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(c.gameObject) > 0)
                    issues.Add("Missing script " + c.name);
                if (c.GetType().Assembly.GetName().Name != "FrameWork") continue;
                using var serialized = new SerializedObject(c);
                using var field = serialized.GetIterator();
                while (field.NextVisible(true))
                    if (field.propertyType == SerializedPropertyType.ObjectReference && !field.objectReferenceValue &&
                        HasId(field)) issues.Add("Broken " + c.name + "." + field.propertyPath);
            }
            if (includeRepairs) issues.AddRange(Repairs(components, plan).Select(f => "Repair " + f));
            return issues.ToArray();
        }

        [MenuItem("Tools/FrameWork/Health Check")]
        static void Check()
        {
            var report = Health(true);
            EditorUtility.DisplayDialog("FrameWork " + Read().version, report.Length == 0 ? "OK" : string.Join("\n", report), "OK");
        }

        [MenuItem("Tools/FrameWork/Repair References")]
        static void Repair()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage() != null) return;
            var fixes = Repairs().ToArray();
            if (fixes.Length == 0) { Check(); return; }
            if (!EditorUtility.DisplayDialog("Repair", string.Join("\n", fixes.Select(f => f.ToString())), "Áp dụng","Hủy")) return;
            Undo.IncrementCurrentGroup();
            foreach (var fix in fixes)
            {
                var so = new SerializedObject(fix.owner);
                if (!Empty(so, fix.field)) continue;
                so.FindProperty(fix.field).objectReferenceValue = fix.value;
                so.ApplyModifiedProperties();
            }
            Undo.IncrementCurrentGroup();
        }
    }
}
