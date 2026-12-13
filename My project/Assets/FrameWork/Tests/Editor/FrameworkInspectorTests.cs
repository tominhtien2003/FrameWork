using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace FrameWork.Tests
{
    public sealed class FrameworkInspectorTests
    {
        private sealed class State : HfsmState<int>
        {
            public State(string name) : base(name) { }
        }

        private static EditorWindow FindMonitor() =>
            Resources.FindObjectsOfTypeAll<EditorWindow>()
                .FirstOrDefault(window => window.GetType().FullName == "FrameWork.HfsmMonitor");

        [UnityTest]
        public IEnumerator HfsmMonitorRepaintsWhenHistoryIsEnabledDisabledAndRestored()
        {
            var existing = FindMonitor();
            var machine = new Hfsm<int>(0);
            var idle = new State("Idle");
            var walk = new State("Walk");
            machine.AddState(idle);
            machine.AddState(walk);
            try
            {
                machine.EnableHistory(2);
                machine.Start(idle);
                Assert.IsTrue(machine.ChangeState(walk, "move"));
                Assert.AreEqual("move", machine.GetHistory(0).Reason);
                Assert.IsTrue(EditorApplication.ExecuteMenuItem("Tools/FrameWork/HFSM Monitor"));
                yield return null;
                var monitor = FindMonitor();
                Assert.IsNotNull(monitor);
                monitor.Repaint();
                yield return null;

                machine.EnableHistory(0);
                Assert.IsTrue(machine.ChangeState(idle, "stop"));
                Assert.AreEqual(0, machine.HistoryCount);
                monitor.Repaint();
                yield return null;

                machine.EnableHistory(1);
                Assert.IsTrue(machine.ChangeState(walk, "resume"));
                Assert.AreEqual(1, machine.HistoryCount);
                Assert.AreEqual("resume", machine.GetHistory(0).Reason);
                monitor.Repaint();
                yield return null;
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                machine.EnableHistory(0);
                machine.Stop();
                if (existing == null)
                {
                    var opened = FindMonitor();
                    if (opened != null) opened.Close();
                }
            }
        }

        [Test]
        public void FeedbackUsesItsCustomInspectorAndReadsTheAssignedPresetWithoutPlaying()
        {
            var host = new GameObject("Feedback Inspector") { hideFlags = HideFlags.HideAndDontSave };
            var preset = ScriptableObject.CreateInstance<FeedbackPreset>();
            UnityEditor.Editor inspector = null;
            try
            {
                var feedback = host.AddComponent<Feedback>();
                var entry = new FeedbackEntry { Type = FeedbackType.Event };
                int calls = 0;
                entry.Action.AddListener(() => calls++);
                preset.Entries.Add(entry);
                feedback.Preset = preset;
                inspector = UnityEditor.Editor.CreateEditor(feedback);
                Assert.IsNotNull(inspector);
                Assert.AreEqual("FrameWork.Editor.FeedbackEditor", inspector.GetType().FullName);
                Assert.AreSame(preset, inspector.serializedObject.FindProperty("preset").objectReferenceValue);
                Assert.AreSame(entry, feedback.EffectiveEntries[0]);
                Assert.IsFalse(feedback.IsPlaying);
                Assert.AreEqual(0, calls);
            }
            finally
            {
                if (inspector != null) Object.DestroyImmediate(inspector);
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(preset);
            }
        }
    }
}
