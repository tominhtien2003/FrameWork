#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using FrameWork.Examples;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FrameWork.Tests
{
    public sealed class RewardPlaygroundTests
    {
        private const string Path = "Assets/FrameWork/SceneExample/Reward Playground.unity";
        private Scene scene;
        private string prefix;
        private UnityEngine.Random.State random;

        [UnityTearDown]
        public IEnumerator UnloadAndRemoveTestProfile()
        {
            if (prefix == null) yield break;
            try
            {
                if (scene.IsValid() && scene.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(scene);
            }
            finally
            {
                RewardPlayground.TestId = null;
                foreach (string name in new[] { "inventory", "login", "tasks", "wheel" })
                    foreach (string suffix in new[] { "", ".pending", ".sequence", ".day", ".used" })
                        PlayerPrefs.DeleteKey(prefix + name + suffix);
                PlayerPrefs.Save();
                UnityEngine.Random.state = random;
                prefix = null;
            }
        }

        private RewardPlayground FindPlayground()
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var playground = root.GetComponentInChildren<RewardPlayground>();
                if (playground != null) return playground;
            }
            return null;
        }

        private IndicatorButtonView FindVisibleIndicator(RewardPlayground lab)
        {
            var target = lab.Indicator.CurrentTarget;
            if (target == null || target.Actions.Count == 0) return null;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var button in root.GetComponentsInChildren<IndicatorButtonView>())
                    if (button.IsVisible && button.Action == target.Actions[0]) return button;
            return null;
        }

        private void AssertWheelGraphics()
        {
            Canvas.ForceUpdateCanvases();
            var dials = new List<RewardDial>();
            foreach (var root in scene.GetRootGameObjects())
                dials.AddRange(root.GetComponentsInChildren<RewardDial>());
            Assert.AreEqual(2, dials.Count);
            Assert.AreNotEqual(dials[0].pointer, dials[1].pointer, "Expected one wheel and one pointer");
            foreach (var dial in dials)
            {
                var renderer = dial.GetComponent<CanvasRenderer>();
                Assert.IsNotNull(renderer, dial.name);
                var mesh = renderer.GetMesh();
                Assert.IsNotNull(mesh, dial.name);
                Assert.Greater(mesh.vertexCount, 0, dial.name);
            }
        }

        private void Click(string name)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var button in root.GetComponentsInChildren<Button>())
                {
                    if (button.name != name) continue;
                    Assert.IsTrue(button.isActiveAndEnabled && button.IsInteractable(), name + " is disabled");
                    button.onClick.Invoke();
                    return;
                }
            }
            Assert.Fail("Missing active button " + name);
        }

        private static IEnumerator WaitFor(Func<bool> ready, string operation)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 10;
            while (!ready())
            {
                Assert.Less(Time.realtimeSinceStartupAsDouble, deadline, operation);
                yield return null;
            }
        }

        private IEnumerator AssertSpin(RewardPlayground lab, bool watchAd)
        {
            var balances = new Dictionary<string, int>();
            foreach (var slot in lab.Wheel.Config.Slots)
                foreach (var reward in slot.Rewards)
                    balances[reward.Key] = lab.Inventory.GetAmount(reward.Key);
            Click("Spin");
            Assert.IsTrue(lab.Wheel.IsBusy);
            if (watchAd)
            {
                yield return null;
                Click("AdSuccess");
            }
            Assert.IsTrue(lab.Wheel.IsBusy);
            Assert.IsNotNull(lab.Wheel.Pending);
            yield return WaitFor(() => !lab.Wheel.IsBusy, "Wheel did not finish");
            Assert.IsNull(lab.Wheel.Pending);
            int index = lab.Wheel.LastResultIndex;
            Assert.That(index, Is.InRange(0, lab.Wheel.Config.SlotCount - 1));
            Assert.AreEqual(index, lab.Wheel.GetCurrentSlotIndex(), "Pointer does not match the granted slot");
            foreach (var reward in lab.Wheel.Config.Slots[index].Rewards)
                balances[reward.Key] += reward.Amount;
            foreach (var pair in balances)
                Assert.AreEqual(pair.Value, lab.Inventory.GetAmount(pair.Key), pair.Key);
            yield return null;
        }

        private IEnumerator WaitForNewInventory(InventoryService previous)
        {
            yield return WaitFor(() =>
            {
                var current = FindPlayground();
                return current != null && current.Inventory != null && current.Inventory != previous;
            }, "Inventory was not recreated");
            yield return null;
        }

        [UnityTest]
        public IEnumerator SceneButtonsGrantSpendReloadAndResetOnlyTheTestProfile()
        {
            Assert.IsFalse(SceneManager.GetSceneByPath(Path).isLoaded, "Reward Playground is already open.");
            random = UnityEngine.Random.state;
            RewardPlayground.TestId = Guid.NewGuid().ToString("N");
            prefix = "fw.rewardlab." + RewardPlayground.TestId + ".";
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Path, new LoadSceneParameters(LoadSceneMode.Additive));
            scene = SceneManager.GetSceneByPath(Path);
            Assert.IsTrue(scene.isLoaded);
            yield return null;
            var lab = FindPlayground();
            Assert.IsNotNull(lab);
            AssertWheelGraphics();
            Assert.AreEqual(prefix + "login", lab.Login.SaveKey);
            Assert.AreEqual(prefix + "tasks", lab.Tasks.SaveKey);
            Assert.AreEqual(prefix + "wheel", lab.Wheel.SaveKey);
            var inventory = lab.Inventory;
            int initialCoins = inventory.GetAmount("coin");
            int initialGems = inventory.GetAmount("gem");
            Assert.IsTrue(lab.Login.Service.CanClaim);
            Click("LoginClaim");
            Assert.AreEqual(initialCoins + 50, inventory.GetAmount("coin"));
            Assert.IsFalse(lab.Login.Service.CanClaim);
            Assert.IsNull(lab.Login.Pending);
            Assert.IsTrue(PlayerPrefs.HasKey(prefix + "inventory"));

            yield return WaitFor(() => FindVisibleIndicator(lab) != null, "Collect indicator was not shown");
            for (int i = 0; i < 3; i++)
            {
                var collect = FindVisibleIndicator(lab);
                Assert.IsNotNull(collect);
                var pointer = new PointerEventData(EventSystem.current)
                {
                    button = PointerEventData.InputButton.Left,
                    pointerId = -1
                };
                collect.OnPointerDown(pointer);
                collect.OnPointerUp(pointer);
                collect.OnPointerClick(pointer);
                yield return null;
                Assert.AreEqual(i + 1, lab.Tasks.Service.GetProgress("collect"));
            }
            Click("TaskClaim");
            Assert.AreEqual(initialGems + 2, inventory.GetAmount("gem"));
            Assert.AreEqual(3, lab.Tasks.Service.Stars);
            yield return null;
            Click("Exchange");
            Assert.AreEqual(0, lab.Tasks.Service.Stars);
            Assert.AreEqual(initialCoins + 70, inventory.GetAmount("coin"));
            Assert.IsNull(lab.Tasks.Pending);
            Assert.AreEqual(1, lab.Wheel.RemainingFreeSpins);
            yield return AssertSpin(lab, false);
            Assert.AreEqual(0, lab.Wheel.RemainingFreeSpins);

            int coins = inventory.GetAmount("coin"), gems = inventory.GetAmount("gem");
            Click("Spin");
            Assert.IsTrue(lab.Wheel.IsBusy);
            yield return null;
            Click("AdCancel");
            Assert.IsFalse(lab.Wheel.IsBusy);
            Assert.IsNull(lab.Wheel.Pending);
            Assert.AreEqual(coins, inventory.GetAmount("coin"));
            Assert.AreEqual(gems, inventory.GetAmount("gem"));
            yield return null;
            yield return AssertSpin(lab, true);
            coins = inventory.GetAmount("coin");
            gems = inventory.GetAmount("gem");
            Click("Spend");
            Assert.AreEqual(coins - 10, inventory.GetAmount("coin"));
            yield return null;
            Click("Reload");
            yield return WaitForNewInventory(inventory);
            lab = FindPlayground();
            inventory = lab.Inventory;
            Assert.AreEqual(coins - 10, inventory.GetAmount("coin"));
            Assert.AreEqual(gems, inventory.GetAmount("gem"));
            Assert.AreEqual(0, lab.Wheel.RemainingFreeSpins);
            Assert.IsFalse(lab.Login.Service.CanClaim);
            Assert.AreEqual(0, lab.Tasks.Service.Stars);

            Click("Reset");
            yield return null;
            Assert.AreSame(inventory, lab.Inventory);
            Assert.AreEqual(coins - 10, inventory.GetAmount("coin"));
            Click("Reset");
            yield return WaitForNewInventory(inventory);
            lab = FindPlayground();
            Assert.AreEqual(initialCoins, lab.Inventory.GetAmount("coin"));
            Assert.AreEqual(initialGems, lab.Inventory.GetAmount("gem"));
            Assert.IsTrue(lab.Login.Service.CanClaim);
            Assert.AreEqual(1, lab.Wheel.RemainingFreeSpins);
            Assert.AreEqual(0, lab.Tasks.Service.Stars);

            inventory = lab.Inventory;
            Click("Fill");
            yield return null;
            Assert.AreEqual(inventory.Capacity, inventory.UsedSlots);
            Click("LoginClaim");
            yield return null;
            Assert.IsNotNull(lab.Login.Pending);
            Assert.IsFalse(lab.Login.Service.CanClaim);
            Assert.AreEqual(initialCoins, inventory.GetAmount("coin"));
            Assert.IsFalse(lab.loginClaim.IsInteractable());
            Assert.IsTrue(lab.recover.IsInteractable());
            Click("Fill");
            yield return null;
            Assert.AreEqual(0, inventory.GetAmount("box"));
            Assert.IsNotNull(lab.Login.Pending);
            Click("Recover");
            yield return null;
            Assert.IsNull(lab.Login.Pending);
            Assert.AreEqual(initialCoins + 50, inventory.GetAmount("coin"));
            Assert.IsFalse(lab.recover.IsInteractable());
            Assert.IsFalse(lab.loginClaim.IsInteractable());

            yield return WaitFor(() => FindVisibleIndicator(lab) != null, "Indicator missing after reset");
            var button = FindVisibleIndicator(lab);
            Assert.AreSame(lab.target.Actions[0], button.Action);
            Click("Range");
            yield return WaitFor(() => lab.Indicator.CurrentTarget == null, "Target remained selected out of range");
            Assert.IsFalse(button.IsVisible);
            Assert.IsNull(button.Action);
            Click("Range");
            yield return WaitFor(() => FindVisibleIndicator(lab) != null, "Indicator did not return in range");
            Assert.AreSame(lab.target.Actions[0], FindVisibleIndicator(lab).Action);
            Assert.AreEqual(0, lab.Tasks.Service.GetProgress("collect"));

            Click("Mode");
            yield return WaitFor(() => FindVisibleIndicator(lab)?.Action.IsHold == true, "Hold mode was not shown");
            var hold = FindVisibleIndicator(lab);
            Assert.AreEqual(1f, hold.Action.HoldDuration, 0.001f);
            Assert.IsFalse(hold.Action.AutoPlay);
            var press = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left,
                pointerId = -1
            };
            hold.OnPointerDown(press);
            Assert.AreEqual(0, lab.Tasks.Service.GetProgress("collect"));
            yield return WaitFor(() => lab.Tasks.Service.GetProgress("collect") == 1, "Hold did not activate");
            hold.OnPointerUp(press);
            yield return null;
            Assert.AreEqual(1, lab.Tasks.Service.GetProgress("collect"));

            Click("Mode");
            yield return WaitFor(() => FindVisibleIndicator(lab)?.Action.AutoPlay == true, "Auto mode was not shown");
            var auto = FindVisibleIndicator(lab);
            Assert.IsFalse(auto.Action.IsHold);
            Assert.AreEqual(1.4f, auto.Action.AutoDuration, 0.001f);
            yield return WaitFor(() => lab.Tasks.Service.GetProgress("collect") == 2, "Auto did not activate");
            Click("Mode");
            yield return WaitFor(() =>
            {
                var click = FindVisibleIndicator(lab);
                return click != null && !click.Action.IsHold && !click.Action.AutoPlay;
            }, "Click mode was not restored");
            Assert.AreEqual(2, lab.Tasks.Service.GetProgress("collect"));
        }
    }
}
#endif
