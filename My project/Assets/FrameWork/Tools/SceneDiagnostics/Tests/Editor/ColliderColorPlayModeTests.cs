using FrameWork;
using System.Collections;
using System.IO;
using FrameWork.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class ColliderColorPlayModeTests
{
    private const string Prefix = "FrameWork.Tests.ColliderColor.";

    [UnityTest]
    public IEnumerator SavedSceneColorsSurviveDomainReload() => CheckPlayColors(false);

    [UnityTest]
    public IEnumerator SavedSceneColorsSurviveWithoutDomainReload() => CheckPlayColors(true);

    private IEnumerator CheckPlayColors(bool noDomainReload)
    {
        SessionState.SetString(Prefix + "Original", EditorJsonUtility.ToJson(ColliderColorStore.instance));
        SessionState.SetBool(Prefix + "OptionsEnabled", EditorSettings.enterPlayModeOptionsEnabled);
        SessionState.SetInt(Prefix + "Options", (int)EditorSettings.enterPlayModeOptions);
        EditorSettings.enterPlayModeOptionsEnabled = noDomainReload;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        string folder = AssetDatabase.GenerateUniqueAssetPath("Assets/ColliderColorPlayTests");
        AssetDatabase.CreateFolder("Assets", Path.GetFileName(folder));
        SessionState.SetString(Prefix + "Folder", folder);
        string path = folder + "/Color.unity";
        File.WriteAllText(path,
            "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!1 &100\nGameObject:\n" +
            "  m_ObjectHideFlags: 0\n  serializedVersion: 6\n  m_Component:\n  - component: {fileID: 400}\n  - component: {fileID: 650}\n" +
            "  m_Layer: 0\n  m_Name: ColliderColorPlayTarget\n  m_TagString: Untagged\n  m_IsActive: 1\n" +
            "--- !u!4 &400\nTransform:\n  m_ObjectHideFlags: 0\n  m_GameObject: {fileID: 100}\n" +
            "  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}\n  m_LocalPosition: {x: 0, y: 0, z: 0}\n  m_LocalScale: {x: 1, y: 1, z: 1}\n" +
            "  m_Children: []\n  m_Father: {fileID: 0}\n  m_RootOrder: 0\n" +
            "--- !u!65 &650\nBoxCollider:\n  m_ObjectHideFlags: 0\n  m_GameObject: {fileID: 100}\n  m_Material: {fileID: 0}\n" +
            "  m_IsTrigger: 0\n  m_Enabled: 1\n  serializedVersion: 2\n  m_Size: {x: 1, y: 1, z: 1}\n  m_Center: {x: 0, y: 0, z: 0}\n");
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var serialized = new SerializedObject(ColliderColorStore.instance);
        var entries = serialized.FindProperty("entries");
        int index = entries.arraySize; entries.InsertArrayElementAtIndex(index);
        var entry = entries.GetArrayElementAtIndex(index);
        entry.FindPropertyRelative("InstanceId").intValue = 0;
        entry.FindPropertyRelative("Session").stringValue = "";
        entry.FindPropertyRelative("GlobalId").stringValue = "GlobalObjectId_V1-2-" + AssetDatabase.AssetPathToGUID(path) + "-650-0";
        entry.FindPropertyRelative("Color").colorValue = Color.magenta;
        entry.FindPropertyRelative("HasSeeThrough").boolValue = true;
        entry.FindPropertyRelative("SeeThrough").boolValue = false;
        serialized.ApplyModifiedPropertiesWithoutUndo(); serialized.Dispose();
        ColliderColorStore.instance.Persist();
        yield return new EnterPlayMode();
        path = SessionState.GetString(Prefix + "Folder", "") + "/Color.unity";
        var scene = EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Additive));
        yield return null;
        scene = SceneManager.GetSceneByPath(path);
        Assert.IsTrue(scene.isLoaded, "Scene kiểm thử phải được tải xong trước khi đọc collider.");
        Assert.Greater(scene.rootCount, 0, "Scene kiểm thử phải chứa object đã lưu.");
        var collider = scene.GetRootGameObjects()[0].GetComponent<BoxCollider>();
        Assert.IsTrue(ColliderColorStore.instance.TryGet(collider, out var color), "Màu phải được tìm bằng Global ID sau khi scene được tải lại.");
        Assert.AreEqual(Color.magenta, color);
        Assert.IsFalse(ColliderColorStore.instance.SeeThroughFor(collider, true));
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
        EditorSettings.enterPlayModeOptionsEnabled = SessionState.GetBool(Prefix + "OptionsEnabled", false);
        EditorSettings.enterPlayModeOptions = (EnterPlayModeOptions)SessionState.GetInt(Prefix + "Options", 0);
        string original = SessionState.GetString(Prefix + "Original", "");
        if (!string.IsNullOrEmpty(original))
        {
            EditorJsonUtility.FromJsonOverwrite(original, ColliderColorStore.instance);
            ColliderColorStore.instance.Persist();
        }
        string folder = SessionState.GetString(Prefix + "Folder", "");
        if (!string.IsNullOrEmpty(folder)) AssetDatabase.DeleteAsset(folder);
        SessionState.EraseString(Prefix + "Folder");
    }
}
