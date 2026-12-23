using System;
using NUnit.Framework;

namespace FrameWork.Tests
{
    public sealed class GameFlowHotfixTests
    {
        sealed class Listener : IGameFlowListener
        {
            public int Calls;
            public Action<GameFlowState> Callback;

            public void OnGameFlowStateChanged(GameFlowState previous, GameFlowState current)
            {
                Calls++;
                Callback?.Invoke(current);
            }
        }

        [Test]
        public void RemovingEarlierListenerDoesNotCallCurrentListenerTwice()
        {
            var flow = new GameFlowController();
            var earlier = new Listener();
            var current = new Listener { Callback = _ => flow.RemoveListener(earlier) };
            flow.AddListener(earlier);
            flow.AddListener(current);

            flow.ReturnToMenu();
            Assert.That(earlier.Calls, Is.Zero);
            Assert.That(current.Calls, Is.EqualTo(1));

            flow.StartLevel(2);
            Assert.That(earlier.Calls, Is.Zero);
            Assert.That(current.Calls, Is.EqualTo(2));
        }

        [Test]
        public void ReaddingRemovedListenerDefersItUntilAnotherTransition()
        {
            var flow = new GameFlowController();
            var earlier = new Listener();
            var current = new Listener
            {
                Callback = state =>
                {
                    if (state != GameFlowState.Menu) return;
                    flow.RemoveListener(earlier);
                    flow.AddListener(earlier);
                }
            };
            flow.AddListener(earlier);
            flow.AddListener(current);

            flow.ReturnToMenu();
            Assert.That(earlier.Calls, Is.Zero);
            flow.StartLevel(1);
            Assert.That(earlier.Calls, Is.EqualTo(1));
            Assert.That(current.Calls, Is.EqualTo(2));
        }

        [Test]
        public void RejectedStartLevelPreservesStateLevelRevivesAndTimer()
        {
            var flow = new GameFlowController();
            flow.StartLevel(2);
            flow.BeginPlaying();
            flow.CompleteLose();
            flow.RequestRevive();
            flow.BeginPlaying();
            flow.Tick(3f);
            var listener = new Listener();
            flow.AddListener(listener);

            Assert.Throws<InvalidOperationException>(() => flow.StartLevel(9));
            Assert.That(flow.CurrentState, Is.EqualTo(GameFlowState.Playing));
            Assert.That(flow.CurrentLevel, Is.EqualTo(2));
            Assert.That(flow.ReviveCount, Is.EqualTo(1));
            Assert.That(flow.ElapsedInState, Is.EqualTo(3f));
            Assert.That(listener.Calls, Is.Zero);
            flow.CompleteWin();
            flow.StartLevel(9);
            Assert.That(flow.CurrentLevel, Is.EqualTo(9));
            Assert.That(flow.ReviveCount, Is.Zero);
        }

        [Test]
        public void ListenerCanStartNestedTransitionWithoutLosingDispatchState()
        {
            var flow = new GameFlowController();
            var earlier = new Listener();
            var current = new Listener
            {
                Callback = state =>
                {
                    if (state != GameFlowState.Menu) return;
                    flow.RemoveListener(earlier);
                    flow.StartLevel(5);
                    Assert.That(flow.IsNotifying, Is.True);
                }
            };
            flow.AddListener(earlier);
            flow.AddListener(current);
            flow.ReturnToMenu();
            Assert.That(flow.CurrentState, Is.EqualTo(GameFlowState.LoadLevel));
            Assert.That(flow.CurrentLevel, Is.EqualTo(5));
            Assert.That(earlier.Calls, Is.Zero);
            Assert.That(current.Calls, Is.EqualTo(2));
            Assert.That(flow.IsNotifying, Is.False);
        }

        [Test]
        public void ThrowingListenerDoesNotLeaveStaleDispatchState()
        {
            var flow = new GameFlowController();
            var earlier = new Listener();
            var throwing = new Listener
            {
                Callback = _ =>
                {
                    flow.RemoveListener(earlier);
                    throw new InvalidOperationException();
                }
            };
            flow.AddListener(earlier);
            flow.AddListener(throwing);
            Assert.Throws<InvalidOperationException>(() => flow.ReturnToMenu());
            Assert.That(flow.IsNotifying, Is.False);
            Assert.That(flow.RemoveListener(throwing), Is.True);
            flow.AddListener(earlier);
            flow.StartLevel(4);
            Assert.That(earlier.Calls, Is.EqualTo(1));
        }
    }
}
