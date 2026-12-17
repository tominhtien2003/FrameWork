using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FrameWork.Installer
{
    public static class GameGenerator
    {
        public static string[] Presets => new[] { "Idle Tycoon", "Survivor", "Tower Defense", "RPG", "Merge", "Farming", "Runner" };
        static readonly string[] Modules = {
            "ProductionQueue, UpgradeService, OfflineRewardService", "Combatant, Ability, WaveSpawner",
            "PlacementBoard, TargetScanner, Combatant", "InventoryService, QuestService, Progression",
            "PlacementBoard, CraftRecipe", "ProductionQueue, ShopService", "RouteFollower, PoolManager, Progression"
        };

        public static string[] Preview(string name, string preset)
        {
            if (name == null || !Regex.IsMatch(name, @"\A[A-Za-z_][a-zA-Z_0-9]{0,47}\z") ||
                Regex.IsMatch(name, @"^(CON|AUX|NUL|PRN|LPT[1-9]|COM[1-9])$", RegexOptions.IgnoreCase) ||
                Array.IndexOf(Presets, preset) < 0) throw new ArgumentException("Tên game hoặc preset không hợp lệ.");
            string root = "Assets/0_Game/" + name;
            if (Directory.Exists(root) || File.Exists(root) || File.Exists(root + ".meta"))
                throw new IOException("Đích đã tồn tại " + root);
            return new[] { "Scenes/Main.unity", "Prefabs/Root.prefab", "Data/Config.table.csv",
                $"Runtime/{name}Feature.cs", $"Tests/{name}Tests.cs", "README.md",
                $"Runtime/Game.{name}.asmdef", $"Tests/Game.{name}.Tests.asmdef" }
                .Select(path => root + "/" + path).ToArray();
        }

        public static string Generate(string name, string preset)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
                throw new InvalidOperationException("Thoát Play Mode và Prefab Mode trước khi tạo game.");
            var paths = Preview(name, preset);
            string root = "Assets/0_Game/" + name;
            string assembly = "Game." + name;
            string ns = "Generated.Game_" + name;
            string modules = Modules[Array.IndexOf(Presets, preset)];
            void Write(int index, string text)
            {
                using var stream = new FileStream(paths[index], FileMode.CreateNew, FileAccess.Write);
                using var writer = new StreamWriter(stream);
                writer.WriteLine(text);
            }

            var original = SceneManager.GetActiveScene();
            bool empty = SceneManager.sceneCount == 1 && original.IsValid() && string.IsNullOrEmpty(original.path)
                && !original.isDirty && original.rootCount == 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (!empty && string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path))
                    throw new InvalidOperationException("Lưu scene chưa đặt tên trước khi tạo game.");
            foreach (var path in paths) Directory.CreateDirectory(Path.GetDirectoryName(path));
            Write(2, $"id,preset,num_level\nStart,{preset},1");
            AssetDatabase.Refresh();
            var playground = Type.GetType("FrameWork.TemplatePlayground, FrameWork.Features");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, empty ? NewSceneMode.Single : NewSceneMode.Additive);
            try
            {
                if (SceneManager.GetActiveScene() != scene) SceneManager.SetActiveScene(scene);
                if (SceneManager.GetActiveScene() != scene) throw new InvalidOperationException("Không mở được scene mới.");
                var camera = new GameObject("Main Camera", typeof(Camera));
                camera.tag = "MainCamera";
                camera.transform.position = new Vector3(0, 0, -10);
                var game = new GameObject(name);
                if (playground != null)
                {
                    using var component = new SerializedObject(game.AddComponent(playground));
                    component.FindProperty("preset").stringValue = preset;
                    component.FindProperty("config").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(paths[2])
                        ?? throw new IOException("Không đọc được bảng config.");
                    component.ApplyModifiedPropertiesWithoutUndo();
                }
                foreach (var module in modules.Split(','))
                    new GameObject(module.Trim()).transform.SetParent(game.transform, false);
                PrefabUtility.SaveAsPrefabAssetAndConnect(game, paths[1], InteractionMode.AutomatedAction, out bool ok);
                if (!ok || !EditorSceneManager.SaveScene(scene, paths[0])) throw new IOException("Không lưu được scene hoặc prefab.");
            }
            finally
            {
                if (empty) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                else
                {
                    if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
                    EditorSceneManager.CloseScene(scene, true);
                }
            }

            Write(3, $"namespace {ns}\n{{\n    public static class {name}Feature\n    {{\n        public const string Preset = \"{preset}\";\n        public const string Modules = \"{modules}\";\n    }}\n}}");
            Write(4, $"using NUnit.Framework;\nnamespace {ns}\n{{\n    public class {name}Tests\n    {{\n        [Test] public void MatchesPreset() => Assert.AreEqual(\"{preset}\", {name}Feature.Preset);\n    }}\n}}");
            string instructions = playground != null ? "Bấm Play. Dữ liệu demo được xóa khi thoát scene." :
                "Chỉ có khung. Cài Features và tạo lại ở thư mục mới để có bản chơi thử.";
            Write(5, $"# {name} — {preset}\n\nMở Scenes/Main.unity. {instructions} Prefabs/Root.prefab chứa các điểm gắn module đề xuất {modules}. Dùng Game Data Editor để sửa Data/Config.table.csv. Chạy {name}Tests trong Edit Mode.");
            Write(6, $"{{\"name\":\"{assembly}\"}}");
            Write(7, $"{{\"name\":\"{assembly}.Tests\",\"references\":[\"{assembly}\"],\"includePlatforms\":[\"Editor\"],\"optionalUnityReferences\":[\"TestAssemblies\"],\"autoReferenced\":false}}");
            AssetDatabase.Refresh();
            return root;
        }
    }

    public sealed class GameGeneratorWindow : EditorWindow
    {
        string gameName = "NewGame";
        int preset;
        string report;
        [MenuItem("Tools/FrameWork/Game Generator")]
        public static void Open() => GetWindow<GameGeneratorWindow>("Game Generator");

        void OnGUI()
        {
            gameName = EditorGUILayout.TextField("Game", gameName);
            preset = EditorGUILayout.Popup("Preset", preset, GameGenerator.Presets);
            string selected = GameGenerator.Presets[preset];
            try
            {
                var paths = GameGenerator.Preview(gameName, selected);
                EditorGUILayout.HelpBox(string.Join("\n", paths), MessageType.Info);
                if (GUILayout.Button("Tạo khung game"))
                    report = GameGenerator.Generate(gameName, selected);
            }
            catch (Exception ex) { EditorGUILayout.HelpBox(ex.Message, MessageType.Warning); }
            if (!string.IsNullOrEmpty(report)) EditorGUILayout.LabelField("Đã tạo", report);
        }
    }
}
