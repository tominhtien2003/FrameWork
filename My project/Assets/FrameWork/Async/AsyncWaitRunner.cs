#if !UNITASK
using UnityEngine;

namespace FrameWork
{
    // Được AsyncWait tự tạo khi cần; người dùng không cần gắn component vào scene.
    [AddComponentMenu("")]
    internal sealed class AsyncWaitRunner : MonoBehaviour
    {
        private void Update() => AsyncWait.Tick();
        private void OnApplicationQuit() => AsyncWait.Shutdown(this);
        private void OnDestroy() => AsyncWait.Shutdown(this);
    }
}
#endif
