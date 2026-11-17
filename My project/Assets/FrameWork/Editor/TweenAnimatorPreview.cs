using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FrameWork.Editor
{
    /// <summary>One isolated preview session. AnimationMode restores serialized Transform values without baking preview poses.</summary>
    [InitializeOnLoad]
    internal static class TweenAnimatorPreview
    {
        private static TweenAnimator active;
        private static double started;
        private static bool ownsAnimationMode;

        static TweenAnimatorPreview()
        {
            TweenAnimator.PreviewRequested += Begin;
            TweenAnimator.PreviewStopRequested += StopRequested;
            EditorApplication.update += Update;
            EditorApplication.playModeStateChanged += _ => End();
            AssemblyReloadEvents.beforeAssemblyReload += End;
            EditorSceneManager.sceneSaving += BeforeSave;
            EditorSceneManager.sceneClosing += BeforeClose;
            EditorApplication.quitting += End;
            Selection.selectionChanged += End;
            Undo.undoRedoPerformed += End;
        }

        private static void Begin(TweenAnimator animator)
        {
            End();
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                EditorUtility.IsPersistent(animator) || AnimationMode.InAnimationMode())
            {
                Debug.LogWarning("Không thể Preview khi Play Mode, compile, hoặc công cụ khác đang dùng AnimationMode.", animator);
                return;
            }
            if (!animator.Prepare()) return;
            active = animator;
            AnimationMode.StartAnimationMode();
            ownsAnimationMode = true;
            var targets = new List<Transform>();
            animator.CollectTargets(targets);
            foreach (var target in targets) RegisterTransform(target);
            started = EditorApplication.timeSinceStartup;
            animator.Evaluate(0);
            SceneView.RepaintAll();
        }

        private static void RegisterTransform(Transform target)
        {
            var serialized = new SerializedObject(target);
            foreach (string name in new[] { "m_LocalPosition", "m_LocalRotation", "m_LocalScale", "m_LocalEulerAnglesHint", "m_AnchoredPosition" })
            {
                var property = serialized.FindProperty(name);
                if (property == null) continue;
                int count = name == "m_AnchoredPosition" ? 2 : name == "m_LocalRotation" ? 4 : 3;
                for (int axis = 0; axis < count; axis++)
                {
                    string path = name + "." + "xyzw"[axis];
                    var value = serialized.FindProperty(path);
                    AnimationMode.AddPropertyModification(
                        EditorCurveBinding.FloatCurve("", name == "m_AnchoredPosition" ? typeof(RectTransform) : typeof(Transform), path),
                        new PropertyModification {
                            target = target, propertyPath = path,
                            value = value.floatValue.ToString("R", System.Globalization.CultureInfo.InvariantCulture)
                        }, true);
                }
            }
        }

        private static void Update()
        {
            if (!ownsAnimationMode) return;
            if (active == null || !active.isActiveAndEnabled || !AnimationMode.InAnimationMode()) { End(); return; }
            float elapsed = (float)(EditorApplication.timeSinceStartup - started);
            // Preview runs one forward pass, regardless of runtime loop settings, and restores automatically.
            if (elapsed >= active.Duration) { End(); return; }
            active.Evaluate(elapsed);
            SceneView.RepaintAll();
            EditorApplication.QueuePlayerLoopUpdate();
        }

        private static void StopRequested(TweenAnimator animator)
        {
            if (active == animator) End();
        }

        private static void BeforeSave(Scene scene, string path) => End();
        private static void BeforeClose(Scene scene, bool removingScene) => End();

        private static void End()
        {
            var previous = active;
            active = null;
            // AnimationMode restores the exact serialized quaternion and Euler hints, avoiding Euler round-trip drift.
            if (previous != null) previous.Restore();
            if (ownsAnimationMode && AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
            ownsAnimationMode = false;
            SceneView.RepaintAll();
        }
    }
}
