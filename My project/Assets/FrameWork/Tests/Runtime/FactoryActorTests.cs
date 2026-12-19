using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FrameWork.Tests
{
    public sealed class FactoryActorTests
    {
        [UnityTest]
        public IEnumerator MeleeChasesAndKillsPlayerThenPoolGetRestoresHealth()
            => VerifyAttack(ActorRole.Melee);

        [UnityTest]
        public IEnumerator TurretKillsPlayerWithoutMoving()
            => VerifyAttack(ActorRole.Turret);

        static IEnumerator VerifyAttack(ActorRole role)
        {
            var playerConfig = ScriptableObject.CreateInstance<ActorConfig>();
            var attackerConfig = ScriptableObject.CreateInstance<ActorConfig>();
            var root = new GameObject("FactoryActorTests");
            try
            {
                root.SetActive(false);
                root.transform.position = new Vector3(800, 0, 800);
                playerConfig.role = ActorRole.Player;
                playerConfig.health = 10;
                attackerConfig.role = role;
                attackerConfig.health = 20;
                attackerConfig.damage = 5;
                attackerConfig.speed = 10f;
                attackerConfig.radius = 8f;
                attackerConfig.range = role == ActorRole.Turret ? 5f : 1f;
                attackerConfig.cooldown = 0.1f;

                var player = Create(root.transform, playerConfig, Vector3.zero);
                var attacker = Create(root.transform, attackerConfig, Vector3.right * 4f);
                player.gameObject.SetActive(false);
                var manager = root.AddComponent<AuthoredPoolTestManager>();
                root.SetActive(true);
                var pool = manager.CreatePreplaced(new[] { player });
                Assert.AreSame(player, pool.Get());
                var start = attacker.transform.position;
                Physics.SyncTransforms();
                Assert.AreEqual(10, player.Hp);
                float deadline = Time.realtimeSinceStartup + 5f;
                while (player.Hp > 0 && Time.realtimeSinceStartup < deadline)
                    yield return null;

                if (role == ActorRole.Turret)
                    Assert.AreEqual(start, attacker.transform.position);
                else
                    Assert.Less(Vector3.Distance(attacker.transform.position, player.transform.position), 4f);
                Assert.AreEqual(0, player.Hp);
                Assert.IsFalse(player.gameObject.activeSelf);
                Assert.IsFalse(player.GetComponent<ScanTarget>().IsTargetable);
                attacker.gameObject.SetActive(false);
                Assert.AreSame(player, pool.Get());
                Assert.AreEqual(playerConfig.health, player.Hp);
                Assert.IsTrue(player.GetComponent<ScanTarget>().IsTargetable);
            }
            finally
            {
                root.SetActive(false);
                Object.Destroy(root);
                Object.Destroy(playerConfig);
                Object.Destroy(attackerConfig);
            }
            yield return null;
        }

        static FactoryActor Create(Transform parent, ActorConfig config, Vector3 position)
        {
            var item = new GameObject(config.role.ToString());
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.AddComponent<SphereCollider>();
            var marker = item.AddComponent<ScanTarget>();
            var scanner = config.role == ActorRole.Player ? null : item.AddComponent<TargetScanner>();
            var actor = item.AddComponent<FactoryActor>();
            actor.Configure(config, marker, scanner);
            return actor;
        }
    }
}
