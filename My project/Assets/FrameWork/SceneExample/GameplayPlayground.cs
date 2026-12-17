using UnityEngine;
using System.Collections.Generic;
namespace FrameWork.Examples
{
    public sealed class GameplayPlayground : MonoBehaviour
    {
        private readonly SpatialGrid<int> grid = new SpatialGrid<int>(2);
        private readonly List<int> hits = new List<int>();
        private readonly StatService stats = new StatService();
        private float radius = 5;
        private void Awake()
        {
            stats.Define("base", 10);
            stats.DefineDerived("attack", new[] { "base" }, s => s.Get("base") * 2);
            for (int i = 0; i < 1000; i++) grid.Upsert(i,new Vector3(i % 40 - 20, 0, i / 40 - 12));
        }
        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(16,16,520,390), GUI.skin.box);
            GUILayout.Label($"Tấn công {stats.Get("attack")}   •   Gốc {stats.Get("base")}");
            if (GUILayout.Button("Tăng chỉ số gốc")) stats.SetBase("base",stats.Get("base")+1);
            radius = GUILayout.HorizontalSlider(radius, 1, 25);
            grid.Query(Vector3.zero,radius,hits);
            GUILayout.Label($"Bán kính {radius:F1}     {hits.Count}/1000 mục tiêu");
            GUI.color = Color.cyan;
            foreach (int id in hits) GUI.DrawTexture(new Rect(46 + id%40*10,102 + id/40*10,7,7), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUILayout.EndArea();
        }
    }
}
