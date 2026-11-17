using UnityEngine;

namespace FrameWork
{
    // Gỡ rung trước Update của các script di chuyển camera thông thường.
    [AddComponentMenu(""), DefaultExecutionOrder(-10000)]
    internal sealed class CameraShakeRunner : MonoBehaviour
    {
        private void Update() => CameraShake.RestoreOffsets();
        private void OnApplicationQuit() => CameraShake.Shutdown(this, true);
        private void OnDestroy() => CameraShake.Shutdown(this, false);
    }
}
