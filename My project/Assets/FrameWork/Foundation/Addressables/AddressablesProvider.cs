#if FW_ADDRESSABLES
using System.Threading.Tasks;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Object = UnityEngine.Object;

namespace FrameWork
{
    public sealed class AddressablesProvider : IResourceProvider
    {
        public async Task<T> LoadAsync<T>(string key) where T : Object
        {
            var operation = Addressables.LoadAssetAsync<T>(key);
            try
            {
                while (!operation.IsDone) await Task.Yield();
                if (operation.Status != AsyncOperationStatus.Succeeded || operation.Result == null)
                    throw operation.OperationException ?? new System.Collections.Generic.KeyNotFoundException(key);
                return operation.Result;
            }
            catch { Addressables.Release(operation); throw; }
        }
        public void Release<T>(string key, T asset) where T : Object => Addressables.Release(asset);
    }
}
#endif
