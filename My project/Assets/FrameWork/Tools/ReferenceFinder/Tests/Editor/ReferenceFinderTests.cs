using FrameWork;
using FrameWork.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class ReferenceFinderTests
{
    private string folder;
    private string texturePath;
    private string materialPath;
    private string prefabPath;

    [SetUp]
    public void SetUp()
    {
        folder = AssetDatabase.GenerateUniqueAssetPath("Assets/ReferenceFinderTests");
        AssetDatabase.CreateFolder("Assets", System.IO.Path.GetFileName(folder));
        texturePath = folder + "/Texture.asset";
        materialPath = folder + "/Material.mat";
        prefabPath = folder + "/Object.prefab";
        var texture = new Texture2D(1, 1);
        AssetDatabase.CreateAsset(texture, texturePath);
        var shader = Shader.Find("Standard");
        Assert.IsNotNull(shader, "Không tìm thấy shader kiểm thử.");
        var material = new Material(shader) { mainTexture = texture };
        AssetDatabase.CreateAsset(material, materialPath);
        var root = new GameObject("Đối tượng kiểm thử");
        try
        {
            root.AddComponent<MeshRenderer>().sharedMaterial = material;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally { Object.DestroyImmediate(root); }
        AssetDatabase.SaveAssets();
    }

    [TearDown]
    public void TearDown()
    {
        if (!string.IsNullOrEmpty(folder)) AssetDatabase.DeleteAsset(folder);
    }

    [Test]
    public void FindsDirectMaterialAndPrefabReferences()
    {
        Assert.IsTrue(ReferenceFinderWindow.FindReference(materialPath, texturePath, false).Direct);
        Assert.IsTrue(ReferenceFinderWindow.FindReference(prefabPath, materialPath, false).Direct);
    }

    [Test]
    public void IndirectReferencesRespectOption()
    {
        Assert.IsNull(ReferenceFinderWindow.FindReference(prefabPath, texturePath, false));
        var result = ReferenceFinderWindow.FindReference(prefabPath, texturePath, true);
        Assert.IsNotNull(result);
        Assert.IsFalse(result.Direct);
        Assert.AreEqual(prefabPath, result.Path);
    }

    [Test]
    public void FindsPrefabUsedBySavedSceneWithoutOpeningItDuringScan()
    {
        string scenePath = folder + "/Scene.unity";
        // Dữ liệu scene tối thiểu để kiểm tra dependency mà không đổi scene đang mở.
        string guid = AssetDatabase.AssetPathToGUID(prefabPath);
        System.IO.File.WriteAllText(scenePath,
            "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!1001 &1001\nPrefabInstance:\n" +
            "  m_ObjectHideFlags: 0\n  serializedVersion: 2\n  m_Modification:\n" +
            "    serializedVersion: 3\n    m_TransformParent: {fileID: 0}\n    m_Modifications: []\n" +
            "    m_RemovedComponents: []\n    m_RemovedGameObjects: []\n    m_AddedGameObjects: []\n    m_AddedComponents: []\n" +
            "  m_SourcePrefab: {fileID: 100100000, guid: " + guid + ", type: 3}\n");
        AssetDatabase.ImportAsset(scenePath, ImportAssetOptions.ForceSynchronousImport);
        int sceneCount = SceneManager.sceneCount;
        Assert.IsNotNull(ReferenceFinderWindow.FindReference(scenePath, prefabPath, true));
        Assert.AreEqual(sceneCount, SceneManager.sceneCount);
    }

    [Test]
    public void CandidateScopeIncludesOtherAssetsOnlyWhenRequested()
    {
        var basic = ReferenceFinderWindow.CandidatePaths(false);
        CollectionAssert.Contains(basic, prefabPath);
        CollectionAssert.DoesNotContain(basic, materialPath);
        var all = ReferenceFinderWindow.CandidatePaths(true);
        CollectionAssert.Contains(all, materialPath);
        CollectionAssert.Contains(all, texturePath);
        CollectionAssert.DoesNotContain(all, folder);
        foreach (var path in all) StringAssert.StartsWith("Assets/", path);
    }

    [Test]
    public void SceneSearchFindsObjectComponentAndArrayReferences()
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var target = new GameObject("Đích");
            SceneManager.MoveGameObjectToScene(target, scene);
            var host = new GameObject("Nơi tham chiếu");
            SceneManager.MoveGameObjectToScene(host, scene);
            var holder = host.AddComponent<SkinnedMeshRenderer>();
            holder.rootBone = target.transform;
            holder.bones = new[] { target.transform };
            var results = ReferenceFinderWindow.FindSceneReferences(holder, target, false);
            Assert.AreEqual(2, results.Count);
            Assert.AreEqual(holder, results[0].Owner);
            Assert.IsTrue(results.Exists(item => item.Property == "m_RootBone"));
            Assert.IsTrue(results.Exists(item => item.Property == "m_Bones.Array.data[0]"));
            Assert.AreEqual(0, ReferenceFinderWindow.FindSceneReferences(target.transform, target, true).Count);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    [Test]
    public void SceneSearchFindsPrefabInstancesAndIndirectAssetReferences()
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            Assert.AreEqual(1, ReferenceFinderWindow.FindSceneReferences(instance.transform, prefab, false).Count);
            var renderer = instance.GetComponent<MeshRenderer>();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            Assert.AreEqual(0, ReferenceFinderWindow.FindSceneReferences(renderer, texture, false).Count);
            var results = ReferenceFinderWindow.FindSceneReferences(renderer, texture, true);
            Assert.AreEqual(1, results.Count);
            Assert.IsFalse(results[0].Direct);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    [Test]
    public void SceneScopeIncludesInactiveObjectsAndExcludesOtherScenes()
    {
        var first = EditorSceneManager.NewPreviewScene();
        var second = EditorSceneManager.NewPreviewScene();
        try
        {
            var inside = new GameObject("Trong phạm vi");
            SceneManager.MoveGameObjectToScene(inside, first);
            var holder = inside.AddComponent<MeshRenderer>();
            inside.SetActive(false);
            var outside = new GameObject("Ngoài phạm vi");
            SceneManager.MoveGameObjectToScene(outside, second);
            var other = outside.AddComponent<MeshRenderer>();
            var components = ReferenceFinderWindow.SceneComponents(first);
            CollectionAssert.Contains(components, holder);
            CollectionAssert.DoesNotContain(components, other);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(first);
            EditorSceneManager.ClosePreviewScene(second);
        }
    }

    [Test]
    public void BothScannersVisitACyclicGraphOnceAndContinueToLaterFields()
    {
        var host = new GameObject("cyclic graph");
        var selected = new GameObject("selected");
        try
        {
            var probe = host.AddComponent<CyclicReferenceProbe>();
            var a = new CyclicReferenceProbe.Node();
            var b = new CyclicReferenceProbe.Node { target = selected, next = a };
            a.next = b;
            probe.first = a;
            probe.last = selected;
            using (var owner = new SerializedObject(probe))
            {
                int steps = 0;
                foreach (var property in ToolEditorUtility.Properties(owner))
                    Assert.Less(++steps, 100, property.propertyPath);
            }
            Assert.IsEmpty(ToolEditorUtility.MissingReferences(host));
            Assert.AreEqual(2, ReferenceFinderWindow.FindSceneReferences(probe, selected, false).Count);
        }
        finally
        {
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(selected);
        }
    }

    [Test]
    public void IgnoresSelfAndUnrelatedAssets()
    {
        Assert.IsNull(ReferenceFinderWindow.FindReference(texturePath, texturePath, true));
        Assert.IsNull(ReferenceFinderWindow.FindReference(texturePath, prefabPath, true));
    }
}
