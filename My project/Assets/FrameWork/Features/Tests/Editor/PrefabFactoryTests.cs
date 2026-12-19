using System;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FrameWork.Tests
{
    public class PrefabFactoryTests
    {
        [TestCase(ActorRole.Player)]
        [TestCase(ActorRole.Melee)]
        [TestCase(ActorRole.Turret)]
        public void RoundTrip(ActorRole role)
        {
            string id = "Probe_" + Guid.NewGuid().ToString("N");
            var config = ScriptableObject.CreateInstance<ActorConfig>();
            var scene = SceneManager.GetActiveScene();
            string folder = null;
            try
            {
                config.role = role;
                config.radius = 17f;
                string path = PrefabFactory.Preview(id, config);
                var prefab = PrefabFactory.Generate(id, config);
                folder = path;
                Assert.AreEqual(scene, SceneManager.GetActiveScene());
                var actor = prefab.GetComponent<FactoryActor>();
                Assert.IsNull(actor.Error());
                Assert.AreEqual(role, actor.Config.role);
                Assert.AreNotSame(config, actor.Config);
                Assert.AreEqual(role == ActorRole.Player ? 0 : 1, actor.GetComponent<ScanTarget>().Team);
                if (role != ActorRole.Player) Assert.AreEqual(17f, actor.GetComponent<TargetScanner>().Radius);
                Assert.Throws<IOException>(() => PrefabFactory.Generate(id, config));
                Assert.AreSame(prefab, AssetDatabase.LoadAssetAtPath<GameObject>(path + "/" + id + ".prefab"));
            }
            finally
            {
                if (folder != null) AssetDatabase.DeleteAsset(folder);
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void InvalidNameAndRangeRejected()
        {
            var config = ScriptableObject.CreateInstance<ActorConfig>();
            try
            {
                Assert.Throws<ArgumentException>(() => PrefabFactory.Preview("../Player", config));
                config.role = ActorRole.Melee;
                config.range = float.NaN;
                Assert.Throws<ArgumentException>(() => PrefabFactory.Preview("InvalidRange", config));
            }
            finally { UnityEngine.Object.DestroyImmediate(config); }
        }
    }
}
