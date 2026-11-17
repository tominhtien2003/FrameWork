using UnityEngine;

namespace FrameWork
{
    // Cộng rung sau LateUpdate của các script theo dõi camera thông thường.
    [AddComponentMenu(""), DefaultExecutionOrder(10000)]
    internal sealed class CameraShakeLateRunner : MonoBehaviour
    {
        private void LateUpdate() => CameraShake.Tick();
    }
}
