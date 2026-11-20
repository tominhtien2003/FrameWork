using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FrameWork.Editor
{
    [CustomEditor(typeof(UIButtonCustom), true)]
    [CanEditMultipleObjects]
    public sealed class UIButtonCustomEditor : ButtonEditor
    {
        private const string ButtonPrefabGuid = "98aa0710023922644acd79391e428e58";

        [MenuItem("GameObject/UI/Button Custom", false, 2030)]
        private static void CreateButtonCustom(MenuCommand command)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(ButtonPrefabGuid));
            if (prefab == null)
            {
                Debug.LogError("ButtonPrefabCustom.prefab could not be found.");
                return;
            }

            var context = command.context as GameObject ?? Selection.activeGameObject;
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.assetPath == AssetDatabase.GetAssetPath(prefab))
            {
                Debug.LogWarning("ButtonPrefabCustom cannot be nested inside itself.");
                return;
            }

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();

            var scene = stage != null ? stage.scene : SceneManager.GetActiveScene();
            if (context != null && context.scene.IsValid() && (stage == null || context.scene == scene))
                scene = context.scene;

            var parent = context != null && context.scene == scene && context.GetComponentInParent<Canvas>(true) != null
                ? context.transform
                : FindCanvas(scene);
            if (parent == null)
            {
                var previousSelection = Selection.activeGameObject;
                if (!EditorApplication.ExecuteMenuItem("GameObject/UI/Canvas")) return;
                var canvasObject = Selection.activeGameObject;
                if (canvasObject == null || canvasObject == previousSelection || !canvasObject.TryGetComponent<Canvas>(out _)) return;

                if (stage != null && canvasObject.transform.parent == null)
                    Undo.SetTransformParent(canvasObject.transform, stage.prefabContentsRoot.transform, "Place Canvas");
                parent = canvasObject.transform;
            }

            var button = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            GameObjectUtility.EnsureUniqueNameForSibling(button);
            Undo.RegisterCreatedObjectUndo(button, "Create Button Custom");
            Undo.SetCurrentGroupName("Create Button Custom");
            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject = button;
        }

        private static Transform FindCanvas(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var canvas = root.GetComponentInChildren<Canvas>();
                if (canvas != null && canvas.isActiveAndEnabled) return canvas.transform;
            }
            return null;
        }

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            serializedObject.Update();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Custom Button", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("renderTransform"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("applyEffectType"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("hasSound"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("hasEffect"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("hasVibravite"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("onEnter"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("onDown"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("onExit"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("onUp"));
            serializedObject.ApplyModifiedProperties();
        }
    }
}
