using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FrameWork.Editor
{
    public abstract class ButtonInspector : UnityEditor.Editor
    {
        private readonly List<MethodInfo> methods = new List<MethodInfo>();

        protected virtual void OnEnable()
        {
            methods.Clear();
            var seen = new HashSet<MethodInfo>();
            for (Type type = target.GetType(); type != null && type != typeof(Object); type = type.BaseType)
            {
                foreach (MethodInfo method in type.GetMethods(BindingFlags.Instance | BindingFlags.Static |
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (method.GetCustomAttribute<FrameWork.ButtonAttribute>(true) != null &&
                        seen.Add(method.GetBaseDefinition()))
                    {
                        methods.Add(method);
                    }
                }
            }
        }

        public override void OnInspectorGUI()
        {
            foreach (MethodInfo method in methods)
            {
                FrameWork.ButtonAttribute attribute = method.GetCustomAttribute<FrameWork.ButtonAttribute>(true);
                string label = string.IsNullOrEmpty(attribute.Label)
                    ? method.Name : attribute.Label;
                bool supported = !method.IsStatic && !method.ContainsGenericParameters &&
                    method.GetParameters().Length == 0 && method.ReturnType == typeof(void);

                using (new EditorGUI.DisabledScope(!supported))
                {
                    if (GUILayout.Button(label))
                    {
                        foreach (Object selectedTarget in targets)
                        {
                            Undo.RecordObject(selectedTarget, label);
                            try
                            {
                                method.Invoke(selectedTarget, null);
                            }
                            catch (TargetInvocationException exception)
                            {
                                Debug.LogException(exception.InnerException ?? exception, selectedTarget);
                            }
                            finally
                            {
                                if (PrefabUtility.IsPartOfPrefabInstance(selectedTarget))
                                {
                                    PrefabUtility.RecordPrefabInstancePropertyModifications(selectedTarget);
                                }
                                EditorUtility.SetDirty(selectedTarget);
                            }
                        }
                        serializedObject.Update();
                    }
                }

                if (!supported)
                {
                    EditorGUILayout.HelpBox(label + ": [FrameWork.Button] requires a non-static, non-generic void method without parameters.",
                        MessageType.Warning);
                }
            }

            if (methods.Count > 0)
            {
                EditorGUILayout.Space();
            }
            DrawDefaultInspector();
        }
    }

    // Chỉ dùng khi không có custom editor thông thường phù hợp, tránh giành Inspector của thư viện khác.
    [CustomEditor(typeof(MonoBehaviour), true, isFallback = true)]
    [CanEditMultipleObjects]
    public sealed class ComponentButtonInspector : ButtonInspector { }

    [CustomEditor(typeof(ScriptableObject), true, isFallback = true)]
    [CanEditMultipleObjects]
    public sealed class ScriptableObjectButtonInspector : ButtonInspector { }
}
