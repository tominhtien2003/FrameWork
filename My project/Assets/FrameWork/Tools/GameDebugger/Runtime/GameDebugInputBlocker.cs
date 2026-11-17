using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace FrameWork
{
    /// <summary>Khóa bộ nhận input đã chỉ định và input giao diện khi mở bảng debug.</summary>
    internal sealed class GameDebugInputBlocker
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private sealed class State
        {
            public int Count;
            public bool WasEnabled;
        }
        private static readonly Dictionary<Behaviour, State> shared = new Dictionary<Behaviour, State>();
        private readonly HashSet<Behaviour> held = new HashSet<Behaviour>();
        private bool active;
        private int session = -1;
        private static int currentSession;
        private static int activeCount;
        private static readonly List<BaseInputModule> modules = new List<BaseInputModule>();
        private readonly List<BaseInputModule> currentModules = new List<BaseInputModule>();
        private static bool modulesDirty = true;
        internal static bool IsBlocked => activeCount > 0;

        internal void Apply(Behaviour[] targets)
        {
            if (session != currentSession) { held.Clear(); active = false; session = currentSession; }
            if (!active)
            {
                active = true;
                if (activeCount++ == 0)
                {
                    modulesDirty = true;
                    SceneManager.sceneLoaded += SceneLoaded;
                    SceneManager.sceneUnloaded += SceneUnloaded;
                }
            }
            if (targets != null)
                foreach (var target in targets) Hold(target);
            // IMGUI không cần EventSystem, nên vẫn thao tác được khi khóa UI của game.
            if (modulesDirty)
            {
                modules.Clear(); modules.AddRange(Object.FindObjectsOfType<BaseInputModule>());
                modulesDirty = false;
            }
            foreach (var module in modules) Hold(module);
            // EventSystem mới tạo trong runtime vẫn bị khóa mà không cần tìm toàn scene mỗi frame.
            if (EventSystem.current != null)
            {
                currentModules.Clear();
                EventSystem.current.GetComponents(currentModules);
                foreach (var module in currentModules) Hold(module);
            }
        }

        private static void SceneLoaded(Scene scene, LoadSceneMode mode) => modulesDirty = true;
        private static void SceneUnloaded(Scene scene) => modulesDirty = true;

        private void Hold(Behaviour target)
        {
            if (target == null || target is GameDebugOverlay || target is GameDebugProvider) return;
            if (!held.Add(target)) { if (target.enabled) target.enabled = false; return; }
            if (!shared.TryGetValue(target, out var state))
            {
                state = new State { WasEnabled = target.enabled };
                shared.Add(target, state);
            }
            state.Count++;
            target.enabled = false;
        }

        internal void Release()
        {
            if (session != currentSession) { held.Clear(); active = false; session = currentSession; return; }
            if (active)
            {
                active = false;
                if (--activeCount == 0)
                {
                    SceneManager.sceneLoaded -= SceneLoaded;
                    SceneManager.sceneUnloaded -= SceneUnloaded;
                    modules.Clear(); modulesDirty = true;
                }
            }
            foreach (var target in held)
            {
                if (!shared.TryGetValue(target, out var state)) continue;
                if (--state.Count != 0) continue;
                shared.Remove(target);
                if (target != null) target.enabled = state.WasEnabled;
            }
            held.Clear();
            currentModules.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            foreach (var pair in shared)
                if (pair.Key != null) pair.Key.enabled = pair.Value.WasEnabled;
            shared.Clear();
            SceneManager.sceneLoaded -= SceneLoaded;
            SceneManager.sceneUnloaded -= SceneUnloaded;
            modules.Clear(); modulesDirty = true;
            activeCount = 0;
            currentSession++;
        }
#else
        internal static bool IsBlocked => false;
        internal void Apply(Behaviour[] targets) { }
        internal void Release() { }
#endif
    }
}
