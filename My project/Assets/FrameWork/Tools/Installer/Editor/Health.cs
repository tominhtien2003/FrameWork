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

        public static IEnumerable<Fix> Repairs()
        {
            var all = Components().ToArray();
            foreach (var c in all)
            {
                string type = c.GetType().FullName;
                if (c.GetType().Assembly.GetName().Name != "FrameWork") continue;
                var so = new SerializedObject(c);
                if (type == "FrameWork.IndicatorManager")
                {
                    var candidates = all.OfType<Camera>().Where(cam => cam.gameObject.scene == c.gameObject.scene && cam.isActiveAndEnabled).ToArray();
                    if (candidates.Length == 1 && Empty(so, "worldCamera"))
                        yield return new Fix { owner = c, field = "worldCamera", value = candidates[0] };
                }
                if (type == "FrameWork.DailyTaskManager" || type == "FrameWork.DailyLoginManager")
                {
                    var config = type.Replace("Manager","Config").Split('.').Last();
                    var match = Plan().FirstOrDefault(e => e.name == config && e.action == "Reuse");
                    if (match != null && Empty(so, "config"))
                        yield return new Fix { owner = c, field = "config", value = match.existing };
                }
            }
        }

        static bool HasId(SerializedProperty property)
        {
#if UNITY_6000_3_OR_NEWER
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

        public static string[] Health()
        {
            var issues = Dependencies(Scan()).ToList();
            foreach (var e in Plan().Where(e => e.action == "Conflict")) issues.Add("Conflict " + e.name);
            foreach (var c in Components())
            {
                if (c is Transform && GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(c.gameObject) > 0)
                    issues.Add("Missing script " + c.name);
                if (c.GetType().Assembly.GetName().Name != "FrameWork") continue;
                var field = new SerializedObject(c).GetIterator();
                while (field.NextVisible(true))
                    if (field.propertyType == SerializedPropertyType.ObjectReference && !field.objectReferenceValue &&
                        HasId(field)) issues.Add("Broken " + c.name + "." + field.propertyPath);
            }
            return issues.ToArray();
        }

        [MenuItem("Tools/FrameWork/Health Check")]
        static void Check()
        {
            var report = Health().Concat(Repairs().Select(f => "Repair " + f)).ToArray();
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
