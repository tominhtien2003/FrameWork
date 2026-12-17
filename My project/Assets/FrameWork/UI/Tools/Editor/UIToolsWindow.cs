using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FrameWork.Editor
{
    public sealed class UIToolsWindow : EditorWindow
    {
        private int fontType;
        private TMP_FontAsset sourceTmpFont;
        private TMP_FontAsset targetTmpFont;
        private Font sourceLegacyFont;
        private Font targetLegacyFont;
        private string fontResult;

        [MenuItem("Tools/FrameWork/Replace Font")]
        private static void Open() => GetWindow<UIToolsWindow>("Replace Font");

        [MenuItem("Tools/FrameWork/Refresh Scene Themes")]
        private static void RefreshThemes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null) return;
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (var binding in root.GetComponentsInChildren<UIThemeBinding>(true))
            {
                if (binding.theme == null || !binding.TryGetComponent<Graphic>(out var graphic)) continue;
                Undo.RecordObject(graphic, "Refresh UI theme");
                binding.Apply();
                PrefabUtility.RecordPrefabInstancePropertyModifications(graphic);
            }
        }

        private void OnGUI()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                PrefabStageUtility.GetCurrentPrefabStage() != null || !scene.IsValid() || !scene.isLoaded)
            {
                EditorGUILayout.HelpBox("Open a scene in Edit Mode to replace fonts.", MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField("Active Scene", scene.name);
            EditorGUILayout.HelpBox("Replaces matching fonts on UI text in this scene, including inactive objects.", MessageType.Info);

            EditorGUI.BeginChangeCheck();
            fontType = EditorGUILayout.Popup("Text Type", fontType, new[] { "TextMeshPro UI", "Legacy Text" });
            if (fontType == 0)
            {
                sourceTmpFont = (TMP_FontAsset)EditorGUILayout.ObjectField("Source Font", sourceTmpFont, typeof(TMP_FontAsset), false);
                targetTmpFont = (TMP_FontAsset)EditorGUILayout.ObjectField("Replacement Font", targetTmpFont, typeof(TMP_FontAsset), false);
            }
            else
            {
                sourceLegacyFont = (Font)EditorGUILayout.ObjectField("Source Font", sourceLegacyFont, typeof(Font), false);
                targetLegacyFont = (Font)EditorGUILayout.ObjectField("Replacement Font", targetLegacyFont, typeof(Font), false);
            }
            if (EditorGUI.EndChangeCheck()) fontResult = null;

            var selected = Selection.activeGameObject;
            if (selected != null && selected.scene == scene)
            {
                if (fontType == 0 && selected.TryGetComponent<TextMeshProUGUI>(out var tmp) &&
                    GUILayout.Button("Use Selected Object's Font"))
                {
                    sourceTmpFont = tmp.font;
                    fontResult = null;
                }
                if (fontType == 1 && selected.TryGetComponent<Text>(out var legacy) &&
                    GUILayout.Button("Use Selected Object's Font"))
                {
                    sourceLegacyFont = legacy.font;
                    fontResult = null;
                }
            }

            Object source = fontType == 0 ? (Object)sourceTmpFont : sourceLegacyFont;
            Object target = fontType == 0 ? (Object)targetTmpFont : targetLegacyFont;
            using (new EditorGUI.DisabledScope(source == null || target == null || source == target))
            {
                if (GUILayout.Button("Replace in Active Scene"))
                {
                    int count = fontType == 0
                        ? ReplaceFonts<TextMeshProUGUI, TMP_FontAsset>(scene, sourceTmpFont, targetTmpFont,
                            label => label.font, (label, font) => label.font = font)
                        : ReplaceFonts<Text, Font>(scene, sourceLegacyFont, targetLegacyFont,
                            label => label.font, (label, font) => label.font = font);
                    fontResult = $"Updated {count} UI text component(s) in {scene.name}.";
                }
            }

            if (fontResult != null) EditorGUILayout.HelpBox(fontResult, MessageType.Info);
        }

        private void OnSelectionChange() => Repaint();

        private static int ReplaceFonts<TLabel, TFont>(Scene scene, TFont source, TFont target,
            System.Func<TLabel, TFont> getFont, System.Action<TLabel, TFont> setFont)
            where TLabel : Component
            where TFont : Object
        {
            const string undoName = "Replace UI Fonts";
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(undoName);

            int count = 0;
            foreach (var sceneRoot in scene.GetRootGameObjects())
            {
                foreach (var label in sceneRoot.GetComponentsInChildren<TLabel>(true))
                {
                    if (getFont(label) != source) continue;

                    Undo.RecordObject(label, undoName);
                    setFont(label, target);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(label);
                    count++;
                }
            }

            Undo.CollapseUndoOperations(undoGroup);
            if (count > 0) EditorSceneManager.MarkSceneDirty(scene);
            return count;
        }

    }
}
