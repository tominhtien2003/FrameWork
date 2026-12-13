using UnityEditor;
using UnityEngine;

namespace FrameWork.Editor
{
    [CustomEditor(typeof(Feedback))]
    [CanEditMultipleObjects]
    internal sealed class FeedbackEditor : ButtonInspector
    {
        private UnityEditor.Editor preview;

        private void OnDisable()
        {
            if (preview != null) DestroyImmediate(preview);
        }

        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox(Application.isPlaying
                ? "Play phát các entry theo Delay. Stop hủy phần đang chờ và thu hồi hiệu ứng do lượt này tạo ra."
                : "Cấu hình trong Inspector, thử Play/Stop trong Play Mode. Không Preview âm thanh, rung hoặc UnityEvent trong Edit Mode.",
                MessageType.Info);
            if (Application.isPlaying && targets.Length == 1)
            {
                var feedback = (Feedback)target;
                EditorGUILayout.LabelField("Trạng thái", feedback.IsPlaying ? "Đang chạy" : "Đang nghỉ");
                EditorGUILayout.LabelField("Đang chờ / đang phát", feedback.PendingCount + " / " + feedback.ActiveCount);
            }
            base.OnInspectorGUI();
            if (targets.Length != 1 || Application.isPlaying) return;
            var entries = ((Feedback)target).EffectiveEntries;
            if (entries == null) return;
            EditorGUILayout.LabelField("Preview theo thời điểm bắt đầu", EditorStyles.boldLabel);
            float duration = 0.1f;
            foreach (var entry in entries)
                if (entry != null && entry.Enabled) duration = Mathf.Max(duration, entry.Delay);
            foreach (var entry in entries)
            {
                if (entry == null || !entry.Enabled) continue;
                EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(), Mathf.Clamp01(entry.Delay / duration),
                    $"{entry.Delay:0.###} s    {entry.Type}    {entry.Label}");
                if (entry.Type == FeedbackType.Tween && entry.Tween != null && GUILayout.Button("Preview Tween"))
                    entry.Tween.Preview();
                Object asset = entry.Type == FeedbackType.Audio ? (Object)entry.Clip :
                    entry.Type == FeedbackType.Vfx && entry.Prefab != null ? entry.Prefab.gameObject : null;
                if (asset != null && EditorUtility.IsPersistent(asset) && GUILayout.Button("Preview " + asset.name))
                    CreateCachedEditor(asset, null, ref preview);
            }
            if (preview != null && preview.target != null && preview.HasPreviewGUI())
            {
                EditorGUILayout.LabelField(preview.target.name);
                preview.OnInteractivePreviewGUI(GUILayoutUtility.GetRect(100, 150, GUILayout.ExpandWidth(true)), EditorStyles.helpBox);
            }
        }

        public override bool RequiresConstantRepaint() => Application.isPlaying;
    }
}
