using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FrameWork.Editor
{
    /// <summary>Tiện ích dùng chung cho các cửa sổ Editor; không chứa trạng thái quét hay dữ liệu runtime.</summary>
    public static class ToolEditorUtility
    {
        public sealed class ReferenceIssue
        {
            public GameObject Owner;
            public string Component;
            public string Property;
            public bool MissingScript;
            public Component ComponentReference;
        }

        public static GameObject[] SceneObjects(Scene scene, bool includeInactive) => !scene.IsValid() ? Array.Empty<GameObject>() :
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(includeInactive))
                .Select(item => item.gameObject).Where(item => includeInactive || item.activeInHierarchy).ToArray();

        public static string HierarchyPath(GameObject gameObject)
        {
            if (gameObject == null) return "Đối tượng đã bị hủy";
            var names = new List<string>();
            for (var item = gameObject.transform; item != null; item = item.parent)
                names.Add(item.name + "[" + item.GetSiblingIndex() + "]");
            names.Reverse();
            return string.Join("/", names);
        }

        public static void Select(GameObject gameObject, bool frame)
        {
            if (gameObject == null) return;
            Selection.activeGameObject = gameObject;
            EditorGUIUtility.PingObject(gameObject);
            if (frame && SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
        }

        public static void SelectComponent(UnityEngine.Object target)
        {
            if (target == null) return;
            Selection.activeObject = target;
            if (target is Component component) UnityEditorInternal.InternalEditorUtility.SetIsInspectorExpanded(component, true);
            EditorGUIUtility.PingObject(target);
        }

        public static void Inspect(UnityEngine.Object owner, string propertyPath) => FieldInspectorWindow.ShowFor(owner, propertyPath);

        // A managed object may be reached through several fields or through itself.
        public static IEnumerable<SerializedProperty> Properties(SerializedObject owner)
        {
            HashSet<long> visited = null;
            using var property = owner.GetIterator();
            bool descend = true;
            while (property.Next(descend))
            {
                descend = property.propertyType != SerializedPropertyType.ManagedReference ||
                    (visited ??= new HashSet<long>()).Add(property.managedReferenceId);
                yield return property;
            }
        }

        public static List<ReferenceIssue> MissingReferences(GameObject gameObject)
        {
            var found = new List<ReferenceIssue>();
            if (gameObject == null) return found;
            var components = gameObject.GetComponents<Component>();
            for (int index = 0; index < components.Length; index++)
            {
                var component = components[index];
                if (component == null)
                {
                    found.Add(new ReferenceIssue { Owner = gameObject, Component = "Missing Script",
                        Property = "Component[" + index + "]", MissingScript = true });
                    continue;
                }
                // Không đánh giá tính bắt buộc của field; chỉ nhận diện reference hỏng do Unity báo.
                using (var serialized = new SerializedObject(component))
                {
                    foreach (var property in Properties(serialized))
                    {
                        if (property.propertyType == SerializedPropertyType.ObjectReference &&
                            property.objectReferenceValue == null &&
#if UNITY_6000_6_OR_NEWER
                            !property.objectReferenceEntityIdValue.Equals(default(EntityId)))
#else
                            property.objectReferenceInstanceIDValue != 0)
#endif
                            found.Add(new ReferenceIssue { Owner = gameObject, Component = component.GetType().Name,
                                ComponentReference = component, Property = property.propertyPath });
                    }
                }
            }
            return found;
        }
    }
}
