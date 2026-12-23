using UnityEngine;

namespace FrameWork
{
    /// <summary>
    /// Wrapper MonoBehaviour để gắn GameFlowController vào GameBootstrap.
    /// Tự động Tick bằng Time.unscaledDeltaTime khi Pause không chặn được timer khác.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameFlowService : MonoBehaviour, IGameService
    {
        [SerializeField] private GameFlowState initialState = GameFlowState.Boot;
        [SerializeField] private bool strictTransitions = true;
        [SerializeField] private bool autoTick = true;

        public GameFlowController Flow { get; private set; }

        public void Init()
        {
            Flow = new GameFlowController(initialState, strictTransitions);
        }

        public void StartService()
        {
        }

        public void Release()
        {
            Flow = null;
        }

        private void Update()
        {
            if (autoTick && Flow != null)
                Flow.Tick(Time.deltaTime);
        }
    }
}
