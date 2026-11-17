using System;

namespace FrameWork
{
    public sealed class TutorialSignalCondition : ITutorialCondition
    {
        private readonly TutorialSignal _signal;
        private readonly int _requiredCount;

        private Action _onSatisfied;
        private int _currentCount;
        private bool _isRunning;
        private bool _isSatisfied;

        public TutorialSignalCondition(TutorialSignal signal, int requiredCount)
        {
            if (signal == null) throw new ArgumentNullException(nameof(signal));
            _signal = signal;
            _requiredCount = Math.Max(1, requiredCount);
        }

        public void Begin(Action onSatisfied)
        {
            if (_isRunning || onSatisfied == null)
            {
                return;
            }

            _onSatisfied = onSatisfied;
            _currentCount = 0;
            _isSatisfied = false;
            _isRunning = true;

            _signal.OnNotified += HandleNotified;
        }

        public void End()
        {
            if (!_isRunning) return;

            _isRunning = false;
            _signal.OnNotified -= HandleNotified;
            _onSatisfied = null;
        }

        private void HandleNotified()
        {
            if (!_isRunning || _isSatisfied)
            {
                return;
            }

            _currentCount++;

            if (_currentCount < _requiredCount)
            {
                return;
            }

            _isSatisfied = true;
            _onSatisfied?.Invoke();
        }
    }
}
