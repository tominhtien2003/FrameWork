using UnityEditor;
using UnityEngine;

namespace FrameWork.Editor
{
    [CustomEditor(typeof(FeedbackPreset))]
    public sealed class FeedbackTimeline : UnityEditor.Editor
    {
        private float time;
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var entries = ((FeedbackPreset)target).Entries;
            if (entries == null) return;
            float end = 0.01f;
            foreach (var e in entries)
                if (e != null && e.Enabled) end = Mathf.Max(end, e.Delay + Length(e));
            time = EditorGUILayout.Slider("Xem mốc (giây)", time, 0, end);
            foreach (var e in entries)
            {
                if (e == null || !e.Enabled) continue;
                var row = EditorGUILayout.GetControlRect(false, 22);
                float x = row.x + row.width * e.Delay / end;
                EditorGUI.DrawRect(new Rect(x,row.y,Mathf.Max(2,row.width * Length(e) / end),20),
                    time >= e.Delay && time <= e.Delay + Length(e) ? new Color(0,0.5f,0.42f) : Color.gray);
                GUI.Label(row, $" {e.Type}   {e.Label}   {e.Delay:0.##}s");
                EditorGUI.DrawRect(new Rect(row.x + row.width * time / end,row.y,1,20), Color.yellow);
            }
        }
        private static float Length(FeedbackEntry e) =>
            e.Type == FeedbackType.Audio && e.Clip != null ? e.Clip.length / Mathf.Max(0.01f,e.Pitch) :
            e.Type == FeedbackType.Vfx ? Mathf.Max(0,e.Duration) : 0;
    }
}
