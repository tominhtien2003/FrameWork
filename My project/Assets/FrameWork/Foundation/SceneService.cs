using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FrameWork
{
    public sealed class SceneService
    {
        private static readonly SemaphoreSlim Gate = new SemaphoreSlim(1, 1);
        public float Progress { get; private set; }
        public bool IsBusy { get; private set; }

        public Task LoadAsync(string name, bool additive = false, CancellationToken token = default) =>
            Change(name, additive, false, token);
        public Task UnloadAsync(string name, CancellationToken token = default) => Change(name, true, true, token);

        private async Task Change(string name, bool additive, bool unload, CancellationToken token)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException(nameof(name));
            await Gate.WaitAsync(token);
            try
            {
                IsBusy = true;
                Progress = 0;
                token.ThrowIfCancellationRequested();
                var scene = SceneManager.GetSceneByPath(name);
                if (!scene.IsValid()) scene = SceneManager.GetSceneByName(name);
                if (unload && (!scene.isLoaded || SceneManager.sceneCount <= 1))
                    throw new InvalidOperationException("Missing or last scene");
                if (!unload && !Application.CanStreamedLevelBeLoaded(name)) throw new ArgumentException(nameof(name));
                if (!unload && additive && scene.isLoaded) throw new InvalidOperationException("Already loaded");
                var op = unload ? SceneManager.UnloadSceneAsync(scene) :
                    SceneManager.LoadSceneAsync(name, additive ? LoadSceneMode.Additive : LoadSceneMode.Single);
                if (op == null) throw new InvalidOperationException("Scene unavailable");
                while (!op.isDone) { Progress = op.progress; await Task.Yield(); }
                Progress = 1;
                // Unity cannot cancel a single load or unload after dispatch.
                if (additive && !unload && token.IsCancellationRequested)
                {
                    var cleanup = SceneManager.UnloadSceneAsync(name);
                    if (cleanup != null) while (!cleanup.isDone) await Task.Yield();
                    token.ThrowIfCancellationRequested();
                }
            }
            finally { IsBusy = false; Gate.Release(); }
        }
    }
}
