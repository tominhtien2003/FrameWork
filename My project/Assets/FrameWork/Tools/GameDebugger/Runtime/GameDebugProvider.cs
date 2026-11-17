using System.Diagnostics;
using UnityEngine;

namespace FrameWork
{
    /// <summary>Đăng ký lệnh tại đây để gameplay không phụ thuộc vào giao diện debug cụ thể.</summary>
    public abstract class GameDebugProvider : MonoBehaviour
    {
        protected abstract void RegisterDebugCommands();
        protected virtual void OnEnable() => RefreshDebugCommands();
        protected virtual void OnDisable() => GameDebug.Unregister(this);
        protected virtual void OnDestroy() => GameDebug.Unregister(this);

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public void RefreshDebugCommands()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            GameDebug.Unregister(this);
            if (!Application.isPlaying || !isActiveAndEnabled) return;
            try { RegisterDebugCommands(); }
            catch (System.Exception exception)
            {
                // Xóa toàn bộ lệnh đăng ký dở nếu cấu hình bị lỗi.
                GameDebug.Unregister(this);
                UnityEngine.Debug.LogException(exception, this);
            }
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RestoreProviders()
        {
            bool hasBuiltins = false;
            // Đăng ký lại khi vào Play Mode với cả Domain Reload và Scene Reload đều tắt.
            foreach (var provider in Resources.FindObjectsOfTypeAll<GameDebugProvider>())
            {
                if (!provider.gameObject.scene.IsValid() || !provider.isActiveAndEnabled) continue;
                provider.RefreshDebugCommands();
                if (provider is GameDebugBuiltins) hasBuiltins = true;
            }
            if (!hasBuiltins)
            {
                var host = new GameObject("[Game Debugger]") { hideFlags = HideFlags.DontSave };
                Object.DontDestroyOnLoad(host);
                host.AddComponent<GameDebugBuiltins>();
            }
        }
#endif
    }
}
