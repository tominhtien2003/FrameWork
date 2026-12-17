using System;
using NUnit.Framework;
using UnityEngine;

namespace FrameWork.Tests
{
    public sealed class HubScopeTests
    {
        private sealed class Probe : IDisposable
        {
            public bool Disposed;
            public void Dispose() => Disposed = true;
        }

        [Test]
        public void InterfaceOverrideIsLocalAndDuplicateLeavesOriginalIntact()
        {
            using var root = new ServiceScope();
            using var child = root.CreateChild();
            var global = new Probe();
            var local = new Probe();
            root.Register<IDisposable>(global);
            Assert.AreSame(global, child.Get<IDisposable>());
            child.Register<IDisposable>(local);
            Assert.Throws<InvalidOperationException>(() => child.Register<IDisposable>(global));
            Assert.AreSame(local, child.Get<IDisposable>());
            Assert.AreSame(global, root.Get<IDisposable>());
        }

        [Test]
        public void ParentDisposalInvalidatesChildWithoutDisposingBorrowedServices()
        {
            var root = new ServiceScope();
            using var child = root.CreateChild();
            var global = new Probe();
            var local = new Probe();
            root.Register<IDisposable>(global);
            child.Register<Probe>(local);
            root.Dispose();
            Assert.IsFalse(child.TryGet<IDisposable>(out _));
            Assert.IsFalse(child.TryGet<Probe>(out _));
            child.Dispose();
            Assert.IsFalse(global.Disposed);
            Assert.IsFalse(local.Disposed);
        }

        [Test]
        public void BootstrapReleaseInvalidatesOldContextAndRestartProvidesFreshScope()
        {
            var host = new GameObject("ScopeTest");
            try
            {
                var bootstrap = host.AddComponent<GameBootstrap>();
                bootstrap.Initialize();
                var first = bootstrap.Context;
                var probe = new Probe();
                first.Register<Probe>(probe);
                Assert.AreSame(probe, bootstrap.Context.Get<Probe>());
                bootstrap.Release();
                Assert.IsFalse(first.TryGet<Probe>(out _));
                Assert.IsFalse(probe.Disposed);
                bootstrap.Initialize();
                Assert.AreNotSame(first, bootstrap.Context);
                Assert.IsFalse(bootstrap.Context.TryGet<Probe>(out _));
            }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }
    }
}
