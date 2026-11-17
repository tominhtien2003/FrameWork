using UnityEngine;

namespace FrameWork
{
    // TimerService tự tạo và tắt Update khi không có timer; không cần gắn vào scene.
    [AddComponentMenu("")]
    internal sealed class TimerServiceRunner : MonoBehaviour
    {
        private void Update() => TimerService.Tick();
        private void OnApplicationQuit() => TimerService.Shutdown(this, true);
        private void OnDestroy() => TimerService.Shutdown(this, false);
    }
}
