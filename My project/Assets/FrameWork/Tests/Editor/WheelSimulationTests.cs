using UnityEngine;
using NUnit.Framework;

namespace FrameWork.Tests
{
    public class WheelSimulationTests
    {
        [Test]
        public void SimulationPreservesRandomAndExcludesZeroWeight()
        {
            var config = ScriptableObject.CreateInstance<LuckyWheelConfig>();
            var state = Random.state;
            try
            {
                config.Slots.Add(new LuckyWheelSlot { Weight = 0 });
                config.Slots.Add(new LuckyWheelSlot { Weight = 2 });
                CollectionAssert.AreEqual(new[] { 0, 10000 }, WheelSimulation.Draw(config, 10000, 42));
                Assert.AreEqual(state, Random.state);
            }
            finally { Random.state = state; Object.DestroyImmediate(config); }
        }
    }
}
