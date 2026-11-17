using System;

namespace FrameWork
{
    public sealed class TutorialContinueCondition : ITutorialCondition
    {
        private readonly ITutorialContinueSource _source;

        private Action _onCompleted;
        private bool _isRunning;
        private bool _isCompleted;

        public TutorialContinueCondition(ITutorialContinueSource source)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
        }

        public void Begin(Action onCompleted)
        {
            if (_isRunning || onCompleted == null)
            {
                return;
            }

            _onCompleted = onCompleted;
            _isCompleted = false;
            _isRunning = true;

            _source.ContinuePressed += HandleContinuePressed;
            _source.SetContinueVisible(true);
        }

        public void End()
        {
            if (!_isRunning)
            {
                return;
            }

            _isRunning = false;
            _source.ContinuePressed -= HandleContinuePressed;
            _source.SetContinueVisible(false);
            _onCompleted = null;
        }

        private void HandleContinuePressed()
        {
            if (!_isRunning || _isCompleted)
            {
                return;
            }

            _isCompleted = true;
            _onCompleted?.Invoke();
        }
    }
}
