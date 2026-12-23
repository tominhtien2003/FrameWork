using System;
using System.Collections.Generic;

namespace FrameWork
{
    public enum GameFlowState
    {
        Boot = 0,
        Menu = 1,
        LoadLevel = 2,
        Countdown = 3,
        Playing = 4,
        Pause = 5,
        Win = 6,
        Lose = 7,
        Revive = 8,
        NextLevel = 9
    }

    public interface IGameFlowListener
    {
        void OnGameFlowStateChanged(GameFlowState previous, GameFlowState current);
    }

    /// <summary>
    /// State machine vòng đời màn chơi thuần C#, zero-alloc khi Tick và chuyển trạng thái.
    /// Mặc định bật strictTransitions để chặn chuyển trạng thái sai (VD: Boot -> Win).
    /// </summary>
    public sealed class GameFlowController
    {
        private readonly List<IGameFlowListener> _listeners = new List<IGameFlowListener>(4);
        private readonly bool _strictTransitions;
        private bool _notifying;
        private bool _hasRemovedListeners;
        private int _transitionDepth;

        public GameFlowState CurrentState { get; private set; }
        public GameFlowState PreviousState { get; private set; }
        public int CurrentLevel { get; private set; }
        public float ElapsedInState { get; private set; }
        public int ReviveCount { get; private set; }

        public event Action<GameFlowState, GameFlowState> StateChanged;

        public GameFlowController(GameFlowState initialState = GameFlowState.Boot, bool strictTransitions = true)
        {
            CurrentState = initialState;
            PreviousState = initialState;
            _strictTransitions = strictTransitions;
        }

        public void AddListener(IGameFlowListener listener)
        {
            if (listener == null) throw new ArgumentNullException(nameof(listener));
            if (!_listeners.Contains(listener)) _listeners.Add(listener);
        }

        public bool RemoveListener(IGameFlowListener listener)
        {
            if (listener == null) return false;
            int index = _listeners.IndexOf(listener);
            if (index < 0) return false;

            // Preserve listener positions until the outermost dispatch finishes.
            if (_transitionDepth == 0) _listeners.RemoveAt(index);
            else
            {
                _listeners[index] = null;
                _hasRemovedListeners = true;
            }
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime < 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
            if (CurrentState == GameFlowState.Pause) return;
            ElapsedInState += deltaTime;
        }

        public static bool IsTransitionAllowed(GameFlowState from, GameFlowState to)
        {
            if (from == to) return false;
            switch (from)
            {
                case GameFlowState.Boot:
                    return to == GameFlowState.Menu || to == GameFlowState.LoadLevel;
                case GameFlowState.Menu:
                    return to == GameFlowState.LoadLevel;
                case GameFlowState.LoadLevel:
                    return to == GameFlowState.Countdown || to == GameFlowState.Playing || to == GameFlowState.Menu;
                case GameFlowState.Countdown:
                    return to == GameFlowState.Playing || to == GameFlowState.Pause || to == GameFlowState.Menu;
                case GameFlowState.Playing:
                    return to == GameFlowState.Pause || to == GameFlowState.Win || to == GameFlowState.Lose || to == GameFlowState.Menu;
                case GameFlowState.Pause:
                    return to == GameFlowState.Playing || to == GameFlowState.Countdown || to == GameFlowState.LoadLevel || to == GameFlowState.Menu;
                case GameFlowState.Win:
                    return to == GameFlowState.NextLevel || to == GameFlowState.LoadLevel || to == GameFlowState.Menu;
                case GameFlowState.Lose:
                    return to == GameFlowState.Revive || to == GameFlowState.LoadLevel || to == GameFlowState.Menu;
                case GameFlowState.Revive:
                    return to == GameFlowState.Countdown || to == GameFlowState.Playing || to == GameFlowState.Lose || to == GameFlowState.Menu;
                case GameFlowState.NextLevel:
                    return to == GameFlowState.LoadLevel || to == GameFlowState.Menu;
                default:
                    return false;
            }
        }

        public bool TryTransitionTo(GameFlowState next)
        {
            if (!CanTransitionTo(next)) return false;
            ApplyTransition(next);
            return true;
        }

        private bool CanTransitionTo(GameFlowState next)
        {
            if (_strictTransitions && !IsTransitionAllowed(CurrentState, next)) return false;
            if (CurrentState == next) return false;

            if (_transitionDepth >= 8)
                throw new InvalidOperationException("GameFlow re-entrant transition depth exceeded.");

            return true;
        }

        private void ApplyTransition(GameFlowState next)
        {
            GameFlowState previous = CurrentState;
            PreviousState = previous;
            CurrentState = next;
            ElapsedInState = 0f;

            int listenerCount = _listeners.Count;
            bool wasNotifying = _notifying;
            _transitionDepth++;
            try
            {
                StateChanged?.Invoke(previous, next);
                _notifying = true;
                // Listeners added during this dispatch start with the next transition.
                for (int i = listenerCount - 1; i >= 0; i--)
                    _listeners[i]?.OnGameFlowStateChanged(previous, next);
            }
            finally
            {
                _notifying = wasNotifying;
                if (--_transitionDepth == 0 && _hasRemovedListeners)
                    CompactListeners();
            }
        }

        private void CompactListeners()
        {
            int write = 0;
            for (int read = 0; read < _listeners.Count; read++)
            {
                var listener = _listeners[read];
                if (listener != null) _listeners[write++] = listener;
            }
            _listeners.RemoveRange(write, _listeners.Count - write);
            _hasRemovedListeners = false;
        }

        public void TransitionTo(GameFlowState next)
        {
            if (!TryTransitionTo(next))
                throw new InvalidOperationException($"Invalid GameFlow transition: {CurrentState} -> {next}.");
        }

        public void StartLevel(int levelIndex)
        {
            if (levelIndex < 0) throw new ArgumentOutOfRangeException(nameof(levelIndex));
            if (!CanTransitionTo(GameFlowState.LoadLevel))
                throw new InvalidOperationException($"Invalid GameFlow transition: {CurrentState} -> {GameFlowState.LoadLevel}.");

            CurrentLevel = levelIndex;
            ReviveCount = 0;
            ApplyTransition(GameFlowState.LoadLevel);
        }

        public void BeginCountdown() => TransitionTo(GameFlowState.Countdown);
        public void BeginPlaying() => TransitionTo(GameFlowState.Playing);
        public void Pause() => TransitionTo(GameFlowState.Pause);
        public void Resume() => TransitionTo(GameFlowState.Playing);
        public void CompleteWin() => TransitionTo(GameFlowState.Win);
        public void CompleteLose() => TransitionTo(GameFlowState.Lose);

        public void RequestRevive()
        {
            TransitionTo(GameFlowState.Revive);
            ReviveCount++;
        }

        public void AdvanceNextLevel()
        {
            TransitionTo(GameFlowState.NextLevel);
            CurrentLevel++;
        }

        public void ReturnToMenu() => TransitionTo(GameFlowState.Menu);

        public bool IsNotifying => _notifying;
    }
}
