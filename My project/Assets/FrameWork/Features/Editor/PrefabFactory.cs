using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FrameWork
{
    public sealed class PrefabFactory : EditorWindow
    {
        const string Root = "Assets/0_Game/Prefabs/";
        [SerializeField] string actorName = "MeleeEnemy";
        [SerializeField] ActorConfig draft;
        [SerializeField] bool tests;
        string message;

        [MenuItem("Tools/FrameWork/Prefab Factory")]
        public static void Open() => GetWindow<PrefabFactory>("Prefab Factory");

        void OnEnable()
        {
            if (draft) return;
            draft = CreateInstance<ActorConfig>();
            draft.hideFlags = HideFlags.HideAndDontSave;
            draft.role = ActorRole.Melee;
        }

        void OnDisable()
        {
            if (draft) DestroyImmediate(draft);
        }

        public static string Preview(string id, ActorConfig settings)
        {
            if (id == null || !Regex.IsMatch(id, @"\A[A-Za-z_][A-Za-z0-9_]{0,47}\z") ||
                Regex.IsMatch(id, @"^(CON|AUX|NUL|PRN|LPT[1-9]|COM[1-9])$", RegexOptions.IgnoreCase))
                throw new ArgumentException("Tên cần 1–48 chữ Latin, số hoặc _, không bắt đầu bằng số hoặc là tên thiết bị.");
            if (!settings) throw new ArgumentNullException(nameof(settings));
            if (settings.Error() is string error) throw new ArgumentException(error);
            string folder = Root + id;
            if (File.Exists(folder) || Directory.Exists(folder) || File.Exists(folder + ".meta"))
                throw new IOException("Đích đã tồn tại: " + folder);
            return folder;
        }

        public static GameObject Generate(string id, ActorConfig settings, bool createTest = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
                throw new InvalidOperationException("Thoát Play Mode và Prefab Mode trước khi tạo.");
            string folder = Preview(id, settings);
            string path = folder + "/" + id;
            Directory.CreateDirectory(Root);
            AssetDatabase.Refresh();
            Preview(id, settings);
            string folderGuid = AssetDatabase.CreateFolder(Root.TrimEnd('/'), id);
            if (string.IsNullOrEmpty(folderGuid))
                throw new IOException("Không tạo được " + folder);
            GameObject go = null;
            Scene scene = default;
            try
            {
                if (AssetDatabase.GUIDToAssetPath(folderGuid) != folder)
                    throw new IOException("Đích thay đổi khi tạo thư mục.");
                var config = Instantiate(settings);
                config.hideFlags = HideFlags.None;
                AssetDatabase.CreateAsset(config, path + ".asset");
                if (!AssetDatabase.Contains(config)) throw new IOException("Không lưu được config.");
                scene = EditorSceneManager.NewPreviewScene();
                var role = config.role;
                go = GameObject.CreatePrimitive(role == ActorRole.Player ? PrimitiveType.Capsule :
                    role == ActorRole.Turret ? PrimitiveType.Cylinder : PrimitiveType.Cube);
                SceneManager.MoveGameObjectToScene(go, scene);
                go.name = id;
                var marker = go.AddComponent<ScanTarget>();
                var scanner = role == ActorRole.Player ? null : go.AddComponent<TargetScanner>();
                go.AddComponent<FactoryActor>().Configure(config, marker, scanner);
                var prefab = PrefabUtility.SaveAsPrefabAsset(go, path + ".prefab", out bool saved);
                if (!saved || !prefab || !prefab.TryGetComponent<FactoryActor>(out var actor) ||
                    actor.Config != config || actor.Error() != null)
                    throw new IOException("Không lưu được prefab hoặc thiếu reference.");
                if (createTest) WriteTest(folder, id, path + ".prefab");
                return prefab;
            }
            catch
            {
                string owned = AssetDatabase.GUIDToAssetPath(folderGuid);
                if (!string.IsNullOrEmpty(owned)) AssetDatabase.DeleteAsset(owned);
                throw;
            }
            finally
            {
                if (go) DestroyImmediate(go);
                if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        static void WriteTest(string folder, string id, string path)
        {
            string dir = folder + "/Tests";
            Directory.CreateDirectory(dir);
            string suite = "Factory_" + id + "_Tests";
            string guid = AssetDatabase.AssetPathToGUID(path);
            File.WriteAllText(dir + "/" + suite + ".asmdef",
                "{\"name\":\"" + suite + "\",\"references\":[\"FrameWork.Features\",\"FrameWork.Core\"]," +
                "\"includePlatforms\":[\"Editor\"],\"optionalUnityReferences\":[\"TestAssemblies\"],\"autoReferenced\":false}");
            File.WriteAllText(dir + "/" + suite + ".cs", $@"using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class {suite}
{{
    [Test]
    public void PrefabReferencesAreValid()
    {{
        string path = AssetDatabase.GUIDToAssetPath(""{guid}"");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Assert.IsNotNull(prefab);
        var actor = prefab.GetComponent<FrameWork.FactoryActor>();
        Assert.IsNotNull(actor);
        Assert.IsNull(actor.Error());
    }}
}}
");
            AssetDatabase.Refresh();
        }

        void OnGUI()
        {
            EditorGUILayout.LabelField("Prefab Factory  /  3D", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            actorName = EditorGUILayout.TextField("Tên prefab", actorName);
            draft.role = (ActorRole)EditorGUILayout.EnumPopup("Mẫu", draft.role);
            draft.health = EditorGUILayout.IntField("Máu", draft.health);
            if (draft.role != ActorRole.Player)
            {
                draft.radius = EditorGUILayout.FloatField("Bán kính quét", draft.radius);
                draft.range = EditorGUILayout.FloatField("Tầm đánh", draft.range);
                draft.damage = EditorGUILayout.IntField("Sát thương", draft.damage);
                draft.cooldown = EditorGUILayout.FloatField("Hồi chiêu (s)", draft.cooldown);
                if (draft.role == ActorRole.Melee) draft.speed = EditorGUILayout.FloatField("Tốc độ", draft.speed);
            }
            tests = EditorGUILayout.Toggle("Tạo test Edit Mode", tests);
            if (EditorGUI.EndChangeCheck()) message = null;
            EditorGUILayout.HelpBox("Collider • ScanTarget • FactoryActor • ActorConfig" +
                (draft.role == ActorRole.Player ? "\nMục tiêu có máu, không có điều khiển." :
                "\nTargetScanner tìm Player của Factory. Không tránh vật cản."), MessageType.Info);
            if (message != null) EditorGUILayout.HelpBox(message, MessageType.Info);
            try { EditorGUILayout.LabelField(Preview(actorName, draft), EditorStyles.wordWrappedLabel); }
            catch (Exception e) { EditorGUILayout.HelpBox(e.Message, MessageType.Warning); return; }
            if (!GUILayout.Button("Tạo prefab và config")) return;
            try
            {
                Selection.activeObject = Generate(actorName, draft, tests);
                message = "Đã tạo " + actorName + ". Đổi tên để tạo prefab tiếp theo.";
            }
            catch (Exception e) { message = e.Message; }
        }
    }
}
