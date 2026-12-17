using UnityEngine;
using UnityEditor;
using System;

namespace FrameWork
{
    public sealed class BalanceWindow : EditorWindow
    {
        [SerializeField] BalanceConfig a = new BalanceConfig(), b = new BalanceConfig();
        [SerializeField] LuckyWheelConfig wheel;
        BalanceResult first, second;
        int[] hits;
        Vector2 scroll;
        string error;

        [MenuItem("Tools/FrameWork/Game Balance Simulator")]
        public static void Open() => GetWindow<BalanceWindow>("Balance A/B");

        void OnGUI()
        {
            using var data = new SerializedObject(this);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.PropertyField(data.FindProperty("a"), true);
            EditorGUILayout.PropertyField(data.FindProperty("b"), true);
            EditorGUILayout.PropertyField(data.FindProperty("wheel"));
            if (data.ApplyModifiedProperties()) { first = second = null; hits = null; }
            if (GUILayout.Button("Mô phỏng A/B và Wheel theo seed A"))
            {
                first = second = null;
                hits = null;
                error = null;
                try
                {
                    var left = BalanceSimulator.Run(a);
                    var right = BalanceSimulator.Run(b);
                    if (wheel) hits = WheelSimulation.Draw(wheel, a.battles, a.seed);
                    first = left;
                    second = right;
                }
                catch (Exception ex) { error = ex.Message; }
            }
            if (error != null) EditorGUILayout.HelpBox(error, MessageType.Error);
            if (first != null)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    Results("A", first);
                    Results("B", second);
                }
                if (hits != null)
                    for (int i = 0; i < hits.Length; i++) Bar($"Ô {i}  {hits[i]}", hits[i], a.battles);
            }
            EditorGUILayout.EndScrollView();
        }

        static void Bar(string label, long value, long max) =>
            EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(), value / (float)Math.Max(1L, max), label);

        static void Results(string title, BalanceResult result)
        {
            using var group = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
            GUILayout.Label(title, EditorStyles.boldLabel);
            Bar($"Thắng {result.wins} / {result.wins + result.losses}", result.wins, result.wins + result.losses);
            Bar($"Hiếm {result.rareDrops}", result.rareDrops, result.wins);
            GUILayout.Label($"Thu {result.income}   Chi {result.cost}   Ròng {result.income - result.cost}");
            for (int i = 0; i < result.levelSeconds.Length; ++i)
            {
                long time = result.levelSeconds[i];
                if (time >= 0) Bar($"Cấp {i+1}   {time}s", time, result.seconds);
                else GUILayout.Label($"Cấp {i+1} chưa đạt");
            }
            foreach (var issue in result.warnings) EditorGUILayout.HelpBox(issue, MessageType.Warning);
        }
    }
}
