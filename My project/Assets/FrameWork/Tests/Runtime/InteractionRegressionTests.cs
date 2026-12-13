using System.Collections;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FrameWork.Tests
{
    public class InteractionRegressionTests
    {
        private GameObject root;

        [SetUp]
        public void SetUp() => root = new GameObject("Interaction tests");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        private GameObject Child(string name, Transform parent = null)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent != null ? parent : root.transform, false);
            return child;
        }

        private static void Set(object owner, string field, object value) =>
            owner.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, value);

        [Test]
        public void InactivePlacementParentCannotConsumeACell()
        {
            var grid = root.AddComponent<PlacementGrid>();
            var controller = root.AddComponent<PlacementController>();
            var prefab = Child("Item").AddComponent<PlacementObject>();
            var parent = Child("Placed");
            parent.SetActive(false);
            controller.Configure(grid, parent: parent.transform);
            Assert.IsTrue(controller.Begin(Vector2Int.one, prefab));
            Assert.AreEqual(PlacementStatus.Available, controller.AimCell(Vector2Int.zero));
            Assert.IsFalse(controller.TryPlace(out var rejected));
            Assert.IsNull(rejected);
            Assert.AreEqual(0, parent.transform.childCount);
            Assert.AreEqual(PlacementStatus.Available, grid.Board.Check(Vector2Int.zero, Vector2Int.one));

            parent.SetActive(true);
            Assert.IsTrue(controller.TryPlace(out var placed));
            Assert.AreEqual(PlacementStatus.Occupied, grid.Board.Check(Vector2Int.zero, Vector2Int.one));
            Object.DestroyImmediate(placed.gameObject);
            Assert.AreEqual(PlacementStatus.Available, grid.Board.Check(Vector2Int.zero, Vector2Int.one));
        }

        // The two AsyncWait backends expose different awaitable types.
        private static async Task WaitUntil(System.Func<bool> condition) => await AsyncWait.Until(condition);

        [UnityTest]
        public IEnumerator UntilKeepsLongWaitsAndDefersRequestsAddedFromConditions()
        {
            int left = 0, right = 0, middle = 0, nestedCalls = 0;
            int createdAt = -1, evaluatedAt = -1;
            Task nested = null;
            var first = WaitUntil(() => ++left >= 3);
            var shortWait = WaitUntil(() =>
            {
                middle++;
                createdAt = Time.frameCount;
                nested = WaitUntil(() =>
                {
                    nestedCalls++;
                    evaluatedAt = Time.frameCount;
                    return true;
                });
                return true;
            });
            var last = WaitUntil(() => ++right >= 4);
            for (int i = 0; i < 20; i++)
            {
                if (first.IsCompleted && shortWait.IsCompleted && last.IsCompleted && nested?.IsCompleted == true)
                    break;
                yield return null;
            }

            Assert.IsNotNull(nested);
            foreach (var wait in new[] { first, shortWait, last, nested })
                Assert.AreEqual(TaskStatus.RanToCompletion, wait.Status, wait.Exception?.ToString());
            Assert.AreEqual(3, left);
            Assert.AreEqual(4, right);
            Assert.AreEqual(1, middle);
            Assert.AreEqual(1, nestedCalls);
            Assert.Greater(evaluatedAt, createdAt);
        }

        [TestCase(TargetScanPhysics.Physics2D)]
        [TestCase(TargetScanPhysics.Physics3D)]
        public void ScannerUsesAttachedBodyUntilAMarkerOverridesIt(TargetScanPhysics mode)
        {
            var scanner = Child("Scanner").AddComponent<TargetScanner>();
            Set(scanner, "physicsMode", mode);
            var body = Child("Body");
            body.transform.position = Vector3.right * 2f;
            var hitbox = Child("Collider", body.transform);
            if (mode == TargetScanPhysics.Physics2D)
            {
                body.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
                hitbox.AddComponent<BoxCollider2D>();
                Physics2D.SyncTransforms();
            }
            else
            {
                body.AddComponent<Rigidbody>().isKinematic = true;
                hitbox.AddComponent<BoxCollider>();
                Physics.SyncTransforms();
            }

            Assert.IsTrue(scanner.Scan());
            Assert.AreSame(body.transform, scanner.CurrentTarget);
            var marker = hitbox.AddComponent<ScanTarget>();
            Assert.IsTrue(scanner.Scan());
            Assert.AreSame(marker.transform, scanner.CurrentTarget);
            marker.SetTargetable(false);
            Assert.IsFalse(scanner.Scan());
        }

        [UnityTest]
        public IEnumerator StableIndicatorRechecksVisibilityWhenAnObstacleAppears()
        {
            var manager = Child("Observer").AddComponent<IndicatorManager>();
            manager.Observer = manager.transform;
            Set(manager, "requireLineOfSight", true);
            Set(manager, "selectionInterval", 0f);
            var item = Child("Target");
            item.transform.position = Vector3.forward * 2f;
            item.AddComponent<IndicatorAction>();
            var target = item.AddComponent<IndicatorTarget>();
            int changes = 0;
            manager.SelectionChanged += _ => changes++;
            yield return null;
            yield return null;
            Assert.AreSame(target, manager.CurrentTarget);
            Assert.AreEqual(1, changes);

            var wall = Child("Wall");
            wall.transform.position = Vector3.forward;
            wall.AddComponent<BoxCollider>();
            Physics.SyncTransforms();
            yield return null;
            Assert.IsNull(manager.CurrentTarget);
            Assert.IsFalse(target.IsSelected);
            wall.SetActive(false);
            Physics.SyncTransforms();
            yield return null;
            Assert.AreSame(target, manager.CurrentTarget);
            Assert.AreEqual(3, changes);
        }
    }
}
