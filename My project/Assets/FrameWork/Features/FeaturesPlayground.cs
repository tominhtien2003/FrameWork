using System.Collections.Generic;
using UnityEngine;

namespace FrameWork.Examples
{
    public sealed class FeaturesPlayground : MonoBehaviour
    {
        private WalletService wallet;
        private AchievementService achievements;
        private readonly StatService stats = new StatService();
        private BuffService buffs;
        private WaveSpawner<WaveDemoItem> wave;
        private ConditionSet gate;
        private ConditionContext context;
        private string message = "Bật buff để mở thành tựu.";
        private void Awake()
        {
            stats.Define("power", 5);
            buffs = new BuffService(stats);
            context = new ConditionContext { Stats = stats };
            gate = ScriptableObject.CreateInstance<ConditionSet>();
            gate.Rules.Add(new ConditionRule { Source = ConditionSource.Stat, Key = "power", Comparison = ConditionComparison.AtLeast, Value = 10 });
            wallet = new WalletService(new InventoryService("fw.features.demo.v1", 10, new Dictionary<string,int> { ["coin"] = 100 }));
            achievements = new AchievementService(wallet);
            var prefab = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            prefab.transform.SetParent(transform);
            prefab.transform.localScale = Vector3.one * 0.4f;
            prefab.SetActive(false);
            wave = new WaveSpawner<WaveDemoItem>(new ComponentPool<WaveDemoItem>(
                prefab.AddComponent<WaveDemoItem>(), transform, 10, 10), 10);
        }
        private void Update() { buffs.Tick(Time.deltaTime); wave.Tick(Time.deltaTime); }
        private void OnDestroy() { buffs?.Dispose(); if (gate != null) Destroy(gate); }
        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(12, 12, 310, 300), GUI.skin.box);
            GUILayout.Label($"Lực {stats.Get("power")}   Xu {wallet.GetBalance("coin")}   Đã sinh {wave.Alive}");
            if (GUILayout.Button("Tăng lực 5 giây")) buffs.Apply("gear", "power", 5, 5);
            if (GUILayout.Button("Nhận 10 xu một lần khi đủ 10 lực"))
                message = achievements.Claim("power10", gate, context, "coin", 10).ToString();
            if (GUILayout.Button("Tiêu 1 xu")) message = wallet.TrySpend("coin", 1) ? "Đã tiêu" : "Thiếu xu";
            if (GUILayout.Button("Sinh 10 quả cầu")) wave.StartWave(10, 0.25f, new Bounds(Vector3.right, new Vector3(6, 6, 0)));
            if (GUILayout.Button("Thu hồi")) wave.Clear();
            GUILayout.Label(message);
            GUILayout.EndArea();
        }
    }
}
