#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FrameWork
{
    internal sealed class HfsmMonitor : EditorWindow
    {
        private static readonly List<Func<bool>> panels = new List<Func<bool>>();
        private Vector2 scroll;

        [MenuItem("Tools/FrameWork/HFSM Monitor")]
        private static void Open() => GetWindow<HfsmMonitor>("HFSM Monitor");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetPanels() => panels.Clear();

        private static class Registry<T>
        {
            internal static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Hfsm<T>, Func<bool>> Views = new();
        }

        internal static void Track<T>(Hfsm<T> machine, bool enabled)
        {
            var views = Registry<T>.Views;
            if (views.TryGetValue(machine, out var previous))
            {
                panels.Remove(previous);
                views.Remove(machine);
            }
            if (!enabled) return;
            var weak = new WeakReference<Hfsm<T>>(machine);
            bool Draw()
            {
                if (!weak.TryGetTarget(out var m)) return false;
                EditorGUILayout.LabelField($"{typeof(T).Name}  #{m.GetHashCode():X}    {m.CurrentState?.Name ?? "(stopped)"}", EditorStyles.boldLabel);
                foreach (var rule in m.Rules)
                {
                    EditorGUILayout.BeginHorizontal();
                    var previousColor = GUI.backgroundColor;
                    if (m.IsInState(rule.from)) GUI.backgroundColor = Color.green;
                    GUILayout.Box(rule.from.Name, GUILayout.ExpandWidth(true));
                    GUI.backgroundColor = previousColor;
                    GUILayout.Label("→ " + rule.reason + " →");
                    if (m.IsInState(rule.to)) GUI.backgroundColor = Color.green;
                    GUILayout.Box(rule.to.Name, GUILayout.ExpandWidth(true));
                    GUI.backgroundColor = previousColor;
                    EditorGUILayout.EndHorizontal();
                }
                for (int i = 0; i < m.HistoryCount; i++)
                {
                    var change = m.GetHistory(i);
                    EditorGUILayout.LabelField($"{change.From?.Name ?? "(start)"} → {change.To?.Name ?? "(stop)"}", change.Reason ?? "");
                }
                return true;
            }
            views.Add(machine, Draw);
            panels.Add(Draw);
        }

        private void OnInspectorUpdate() => Repaint();
        private void OnGUI()
        {
            if (panels.Count == 0) EditorGUILayout.HelpBox("Call machine.EnableHistory(32) to track transitions.", MessageType.Info);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            for (int i = panels.Count - 1; i >= 0; i--)
                if (!panels[i]() && Event.current.type == EventType.Layout) panels.RemoveAt(i);
            EditorGUILayout.EndScrollView();
        }
    }
}
#endif
