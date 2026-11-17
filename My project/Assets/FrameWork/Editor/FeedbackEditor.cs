using UnityEditor;
using UnityEngine;

namespace FrameWork.Editor
{
    [CustomEditor(typeof(Feedback))]
    [CanEditMultipleObjects]
    internal sealed class FeedbackEditor : ButtonInspector
    {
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
        }

        public override bool RequiresConstantRepaint() => Application.isPlaying;
    }
}
