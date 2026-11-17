using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    [DisallowMultipleComponent]
    public sealed class TutorialManager : MonoBehaviour, ITutorialContinueSource
    {
        [SerializeField] private TutorialTargetHub tutorialTargetHub;
        [SerializeField] private TutorialUIView tutorialUIView;
    
        /// <summary>
        /// Queue các Sequence đang chờ chạy.
        ///
        /// Set capacity ban đầu để hạn chế Resize allocation.
        /// </summary>
        private readonly Queue<TutorialSequenceSO> _queue = new Queue<TutorialSequenceSO>(8);

        /// <summary>
        /// Tránh enqueue cùng một Sequence nhiều lần.
        /// </summary>
        private readonly HashSet<TutorialSequenceSO> _scheduled = new HashSet<TutorialSequenceSO>();
    
        private TutorialSequenceSO _currentSequence;
        private ITutorialCondition _currentCondition;
        private int _currentStepIndex = -1;
    
        private bool _isInitialized;
        private bool _isReleasing;
        private bool _isAdvancing;
        private bool _advanceRequested;
        private uint _runVersion;
        private event Action ContinuePressed;
        private bool _canContinue;
        private TutorialUIView _continueView;
        public bool IsPlaying => _currentSequence != null;
        public TutorialSequenceSO CurrentSequence => _currentSequence;
        public int CurrentStepIndex => _currentStepIndex;
        public int QueuedCount => _queue.Count;
    
        //Mark Pref
        private ITutorialCompletionStore _completionStore = new PlayerPrefsTutorialCompletionStore();
    
        public void SetCompletionStore(ITutorialCompletionStore completionStore)
        {
            if (completionStore == null) throw new ArgumentNullException(nameof(completionStore));
            if (IsPlaying || _queue.Count > 0)
            {
                throw new InvalidOperationException("Cannot change the completion store while tutorials are scheduled.");
            }
            _completionStore = completionStore;
        }
    
        private void Awake()
        {
            Initialize();
        }

        private void Initialize()
        {
            if (_isInitialized)
            {
                return;
            }
#if UNITY_EDITOR

            if (tutorialTargetHub == null)
            {
                Debug.LogError($"[TutorialManager]: tutorialTargetHub is null");
            }
        
#endif
            if (tutorialTargetHub == null) return;

            tutorialTargetHub.Init();
        
            _isInitialized = true;
        }
        public bool Enqueue(TutorialSequenceSO sequence)
        {
            if (_isReleasing || !isActiveAndEnabled || sequence == null || tutorialTargetHub == null)
            {
                return false;
            }

            Initialize();
            if (!sequence.TryValidate(out string error))
            {
                Debug.LogError($"[TutorialManager] {error}", sequence);
                return false;
            }
            if (IsCompletedOrUnavailable(sequence)) return false;
            // Different assets must not share a persistence identity while scheduled.
            foreach (var scheduled in _scheduled)
                if (scheduled != null && sequence.PlayOnce && scheduled.PlayOnce &&
                    scheduled.SequenceID == sequence.SequenceID && scheduled != sequence)
                {
                    Debug.LogError($"[TutorialManager] Duplicate SequenceID: {sequence.SequenceID}", sequence);
                    return false;
                }
        
            if (!_scheduled.Add(sequence))
            {
                return false;
            }

            _queue.Enqueue(sequence);

            if (!IsPlaying)
            {
                StartNextSequence();
            }

            return true;
        }

        private void StartNextSequence()
        {
            if (_isReleasing || !isActiveAndEnabled || IsPlaying)
            {
                return;
            }

            while (_queue.Count > 0)
            {
                TutorialSequenceSO sequence = _queue.Dequeue();
                if (sequence == null || IsCompletedOrUnavailable(sequence))
                {
                    _scheduled.Remove(sequence);
                    continue;
                }

                _currentSequence = sequence;
                _runVersion++;
                break;
            }

            if (_currentSequence == null) return;
            _currentStepIndex = -1;

            MoveNextStep();
        }
        private void MoveNextStep()
        {
            _advanceRequested = true;
            if (_isAdvancing) return;
            _isAdvancing = true;
            try
            {
                while (_advanceRequested && IsPlaying && !_isReleasing && isActiveAndEnabled)
                {
                    _advanceRequested = false;
                    uint version = _runVersion;
                    try { AdvanceStep(); }
                    catch (Exception exception)
                    {
                        Debug.LogException(exception, this);
                        if (version == _runVersion) CancelCurrent();
                    }
                }
            }
            finally { _isAdvancing = false; _advanceRequested = false; }
        }

        private void AdvanceStep()
        {
            uint version = _runVersion;
            StopCondition();
            if (_runVersion != version || !IsPlaying) return;
            _currentStepIndex++;

            if (_currentStepIndex >= _currentSequence.StepCount)
            {
                CompleteSequence();
                return;
            }

            TutorialStepData step = _currentSequence.GetStep(_currentStepIndex);

            if (step == null || step.CompletionData == null)
            {
                Debug.LogError($"[TutorialManager] Step {_currentStepIndex} không hợp lệ.", _currentSequence);
                Stop();
                return;
            }

            Transform anchor = null;

            if (step.TargetID != null && tutorialTargetHub.TryGet(step.TargetID, out TutorialTarget target))
            {
                anchor = target.Anchor;
            }

            if (tutorialUIView != null) tutorialUIView.Show(step.Instruction, anchor);
            if (_runVersion != version || !IsPlaying || _isReleasing || !isActiveAndEnabled) return;

            _currentCondition = step.CompletionData.CreateRuntime(this);

            if (_currentCondition == null)
            {
                Debug.LogError($"[TutorialManager] Completion của Step '{step.StepName}' không hợp lệ.", _currentSequence);
                Stop();
                return;
            }
        
            ITutorialCondition startedCondition = _currentCondition;

            _currentCondition.Begin(() =>
            {
                if (!ReferenceEquals(_currentCondition, startedCondition))
                {
                    return;
                }

                MoveNextStep();
            });
        }
        /// <summary>Completes the current Continue step, including when no UI view is assigned.</summary>
        public void Continue()
        {
            if (!_canContinue || !IsPlaying || _isReleasing || !isActiveAndEnabled) return;
            ContinuePressed?.Invoke();
        }

        event Action ITutorialContinueSource.ContinuePressed
        {
            add => ContinuePressed += value;
            remove => ContinuePressed -= value;
        }

        void ITutorialContinueSource.SetContinueVisible(bool visible)
        {
            _canContinue = visible;
            if (_continueView != null)
            {
                _continueView.ContinuePressed -= Continue;
            }

            _continueView = visible ? tutorialUIView : null;
            if (_continueView != null)
            {
                _continueView.ContinuePressed += Continue;
            }

            if (tutorialUIView != null) tutorialUIView.SetContinueVisible(visible);
        }

        private void CompleteSequence()
        {
            TutorialSequenceSO completedSequence = _currentSequence;

            try
            {
                if (completedSequence.PlayOnce)
                    _completionStore.MarkCompleted(completedSequence.SequenceID);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
            finally
            {
                CancelCurrent();
            }
        }

        /// <summary>Compatibility alias: cancels the current sequence and starts the next.</summary>
        public void Stop() => CancelCurrent();

        public void CancelCurrent()
        {
            if (_isReleasing) return;
            _isReleasing = true;
            try
            {
                var canceled = _currentSequence;
                _runVersion++;
                _currentSequence = null;
                _currentStepIndex = -1;
                if (!ReferenceEquals(canceled, null)) _scheduled.Remove(canceled);
                StopCondition();
                HideViewSafely();
            }
            finally { _isReleasing = false; }
            StartNextSequence();
        }

        /// <summary>Cancels all work without marking any sequence completed.</summary>
        public void CancelAll()
        {
            Release();
        }

        private void StopCondition()
        {
            if (_currentCondition == null)
            {
                return;
            }

            ITutorialCondition previousCondition = _currentCondition;
            _currentCondition = null;
            try { previousCondition.End(); }
            catch (Exception exception) { Debug.LogException(exception, this); }
        }
        private void Release()
        {
            if (_isReleasing) return;
            _isReleasing = true;
            try
            {
                _currentSequence = null;
                _currentStepIndex = -1;
                _advanceRequested = false;
                _runVersion++;
                _queue.Clear();
                _scheduled.Clear();
                StopCondition();
                HideViewSafely();
            }
            finally { _isReleasing = false; }
        }

        private void HideViewSafely()
        {
            try { if (tutorialUIView != null) tutorialUIView.Hide(); }
            catch (Exception exception) { Debug.LogException(exception, this); }
        }

        private bool IsCompletedOrUnavailable(TutorialSequenceSO sequence)
        {
            try { return sequence.PlayOnce && _completionStore.IsCompleted(sequence.SequenceID); }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                return true;
            }
        }

        private void LateUpdate()
        {
            if (!IsPlaying) return;
            if (tutorialTargetHub == null)
            {
                Debug.LogError("[TutorialManager] Target hub was destroyed; canceling tutorials.", this);
                CancelAll();
                return;
            }
            if (tutorialUIView == null) return;
            var step = _currentSequence.GetStep(_currentStepIndex);
            Transform anchor = null;
            if (step != null && step.TargetID != null && tutorialTargetHub.TryGet(step.TargetID, out var target))
            {
                anchor = target.Anchor;
            }
            if (ReferenceEquals(tutorialUIView.CurrentTarget, anchor))
            {
                return;
            }
            try { tutorialUIView.SetTarget(anchor); }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                CancelCurrent();
            }
        }
        private void OnDestroy()
        {
            Release();
        }

        private void OnDisable()
        {
            Release();
        }
    }
}
