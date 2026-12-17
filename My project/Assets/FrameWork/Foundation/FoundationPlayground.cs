using System;
using UnityEngine;
namespace FrameWork.Examples
{
    public sealed class FoundationPlayground : MonoBehaviour
    {
        private SaveService save;
        private readonly ConfigStore config = new ConfigStore();
        private readonly ResourceService resources = new ResourceService();
        private readonly SceneService scenes = new SceneService();
        private string info = "Đang tải…", sceneName = "";
        private bool busy;
        private void Start() => Run(0);
        private async void Run(int action)
        {
            busy = true;
            try
            {
                if (action == 0) { save = new SaveService("roadmap_demo"); await save.LoadAsync(); }
                if (action == 1) save.Set("points", (int.Parse(save.Get("points", "0")) + 1).ToString());
                if (action == 2) await save.SaveAsync();
                if (action == 3) { save.Reset(); await save.SaveAsync(); }
                if (action == 4)
                {
                    using var lease = await resources.LoadAsync<ScriptableObject>("BadgeCatalog");
                    info = "Asset: " + lease.Value.name;
                    return;
                }
                if (action == 5) await scenes.LoadAsync(sceneName, true);
                if (action == 6) await scenes.UnloadAsync(sceneName);
                if (action == 7) config.Apply("{\"items\":[{\"key\":\"speed\",\"value\":\"2\"}]}");
                info = $"Điểm {save.Get("points", "0")}   Bản {save.Revision}   Chưa lưu {save.Dirty}   Khôi phục {save.Recovered}   Tốc độ {config.Get("speed","1")}";
            }
            catch (Exception e) { info = e.Message; }
            finally { busy = false; }
        }
        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(20,20,560,420), GUI.skin.box);
            GUILayout.Label("Foundation • roadmap_demo");
            GUILayout.Label(info);
            GUI.enabled = !busy;
            string[] actions = { "Tải lại từ đĩa", "Cộng điểm", "Lưu", "Reset demo", "Tải và trả BadgeCatalog", "Tải scene additive", "Gỡ scene", "Đổi config" };
            for (int i = 0; i < actions.Length; i++)
            {
                if (i == 5) { GUILayout.Label("Scene trong Build Settings"); sceneName = GUILayout.TextField(sceneName); }
                if (GUILayout.Button(actions[i])) Run(i);
            }
            GUI.enabled = true;
            GUILayout.Label($"Scene {scenes.Progress:P0}");
            GUILayout.EndArea();
        }
    }
}
