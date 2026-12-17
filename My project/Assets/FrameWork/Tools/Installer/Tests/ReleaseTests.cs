using System;
using NUnit.Framework;

namespace FrameWork.Installer.Tests
{
    public class ReleaseTests
    {
        [Test]
        public void AndroidRequiresBothBackendAndArchitecture()
        {
            var scenes = new[] { "Assets/Game.unity" };
            var none = Array.Empty<string>();
            Assert.AreEqual(2, ReleaseCheck.Inspect(true, false, false, scenes, none, _ => true).Length);
            Assert.AreEqual(1, ReleaseCheck.Inspect(true, true, false, scenes, none, _ => true).Length);
            Assert.IsEmpty(ReleaseCheck.Inspect(true, true, true, scenes, none, _ => true));
            Assert.IsEmpty(ReleaseCheck.Inspect(false, false, false, scenes, none, _ => true));
        }

        [Test]
        public void MissingScenesAndSdkDemoAreReported()
        {
            var none = Array.Empty<string>();
            Assert.AreEqual(1, ReleaseCheck.Inspect(false, false, false, none, none, _ => true).Length);
            var result = ReleaseCheck.Inspect(false, false, false, new[] { "Missing.unity" },
                new[] { "Assets/IntegrationPlayground.cs" }, _ => false);
            Assert.AreEqual(2, result.Length);
            StringAssert.Contains("mock SDK", result[1]);
        }
    }
}
