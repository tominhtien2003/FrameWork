using FrameWork;
using System.Collections.Generic;
using System.Collections;
using System.IO;
using FrameWork.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class SceneDiagnosticsTests
{
    private Scene scene;
    private string folder;

    [SetUp]
    public void SetUp()
    {
        scene = EditorSceneManager.NewPreviewScene();
        folder = AssetDatabase.GenerateUniqueAssetPath("Assets/SceneDiagnosticsTests");
        AssetDatabase.CreateFolder("Assets", Path.GetFileName(folder));
    }

    [TearDown]
    public void TearDown()
    {
        if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
        if (!string.IsNullOrEmpty(folder)) AssetDatabase.DeleteAsset(folder);
    }

    private GameObject ObjectInScene(string name = "Kiểm thử")
    {
        var value = new GameObject(name);
        SceneManager.MoveGameObjectToScene(value, scene);
        return value;
    }

    [Test]
    [Order(-100)]
    public void ColliderViewerCanInitializeAsAnEditorWindow()
    {
        // Khởi tạo qua Unity mới phát hiện API bị cấm trong constructor của ScriptableObject.
        var window = ScriptableObject.CreateInstance<ColliderViewerWindow>();
        try
        {
            Assert.IsNotNull(window);
            var field = typeof(ColliderViewerWindow).GetField("layerNames", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var names = (string[])field.GetValue(window);
            Assert.AreEqual(32, names.Length);
            Assert.AreEqual(LayerMask.LayerToName(0), names[0]);
            LogAssert.NoUnexpectedReceived();
        }
        finally { Object.DestroyImmediate(window); }
    }

    [UnityTest]
    public IEnumerator ColliderViewerCanOpenRepaintAndClose()
    {
        var window = EditorWindow.GetWindow<ColliderViewerWindow>();
        try
        {
            window.Show();
            window.Repaint();
            yield return null;
            window.Repaint();
            yield return null;
            Assert.IsNotNull(window);
            LogAssert.NoUnexpectedReceived();
        }
        finally { window.Close(); }
    }

    [Test]
    public void DisabledColliderViewerDoesNotRescanOnItsUpdateLoop()
    {
        var window = ScriptableObject.CreateInstance<ColliderViewerWindow>();
        try
        {
            var type = typeof(ColliderViewerWindow);
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            type.GetField("show", flags).SetValue(window, false);
            type.GetField("hierarchyDirty", flags).SetValue(window, true);
            type.GetMethod("UpdateViewer", flags).Invoke(window, null);
            Assert.IsTrue((bool)type.GetField("hierarchyDirty", flags).GetValue(window));
        }
        finally { Object.DestroyImmediate(window); }
    }

    [Test]
    public void ScannerDoesNotFlagEmptyOrValidReferences()
    {
        var root = ObjectInScene();
        var renderer = root.AddComponent<SkinnedMeshRenderer>();
        Assert.AreEqual(0, MissingReferenceScannerWindow.Inspect(root).Count);
        renderer.rootBone = root.transform;
        Assert.AreEqual(0, MissingReferenceScannerWindow.Inspect(root).Count);
    }

    [Test]
    public void ScannerReportsMissingMaterialWithPropertyPath()
    {
        var root = ObjectInScene();
        var renderer = root.AddComponent<MeshRenderer>();
        var material = new Material(Shader.Find("Standard"));
        string materialPath = folder + "/Material.mat";
        AssetDatabase.CreateAsset(material, materialPath);
        renderer.sharedMaterial = material;
        string prefabPath = folder + "/MissingMaterial.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        string text = File.ReadAllText(prefabPath).Replace(AssetDatabase.AssetPathToGUID(materialPath), "11111111111111111111111111111111");
        File.WriteAllText(prefabPath, text);
        AssetDatabase.ImportAsset(prefabPath, ImportAssetOptions.ForceSynchronousImport);
        var loaded = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var issues = MissingReferenceScannerWindow.Inspect(loaded);
            Assert.IsTrue(issues.Exists(issue => !issue.MissingScript && issue.Property == "m_Materials.Array.data[0]"));
        }
        finally { PrefabUtility.UnloadPrefabContents(loaded); }
    }

    [Test]
    public void ScannerReportsMissingScript()
    {
        var root = ObjectInScene();
        string prefabPath = folder + "/MissingScript.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        string text = File.ReadAllText(prefabPath).Replace("\r\n", "\n").Replace("m_Component:\n", "m_Component:\n  - component: {fileID: 11400000}\n");
        text += "\n--- !u!114 &11400000\nMonoBehaviour:\n  m_ObjectHideFlags: 0\n" +
            "  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n" +
            "  m_GameObject: {fileID: " + GetGameObjectFileId(text) + "}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n" +
            "  m_Script: {fileID: 11500000, guid: 22222222222222222222222222222222, type: 3}\n  m_Name: \n  m_EditorClassIdentifier: \n";
        File.WriteAllText(prefabPath, text);
        AssetDatabase.ImportAsset(prefabPath, ImportAssetOptions.ForceSynchronousImport);
        var loaded = PrefabUtility.LoadPrefabContents(prefabPath);
        try { Assert.IsTrue(MissingReferenceScannerWindow.Inspect(loaded).Exists(issue => issue.MissingScript)); }
        finally { PrefabUtility.UnloadPrefabContents(loaded); }
    }

    private static string GetGameObjectFileId(string text) =>
        System.Text.RegularExpressions.Regex.Match(text, @"--- !u!1 &(-?\d+)").Groups[1].Value;

    [Test]
    public void SceneScopeIncludesInactiveOnlyWhenRequested()
    {
        var root = ObjectInScene();
        root.SetActive(false);
        CollectionAssert.Contains(ToolEditorUtility.SceneObjects(scene, true), root);
        CollectionAssert.DoesNotContain(ToolEditorUtility.SceneObjects(scene, false), root);
    }

    [Test]
    public void ColliderFiltersRespectLayerTriggerEnabledAndDimension()
    {
        var root = ObjectInScene();
        root.layer = 8;
        var box = root.AddComponent<BoxCollider>();
        Assert.IsTrue(ColliderViewerWindow.Matches(box, true, false, false, false, 1 << 8, 0));
        Assert.IsFalse(ColliderViewerWindow.Matches(box, false, true, true, true, -1, 0));
        Assert.IsFalse(ColliderViewerWindow.Matches(box, true, true, true, true, 1 << 9, 0));
        box.isTrigger = true;
        Assert.IsFalse(ColliderViewerWindow.Matches(box, true, true, true, true, -1, 1));
        Assert.IsTrue(ColliderViewerWindow.Matches(box, true, true, true, true, -1, 2));
        box.enabled = false;
        Assert.IsFalse(ColliderViewerWindow.Matches(box, true, true, true, false, -1, 0));
        Assert.IsTrue(ColliderViewerWindow.Matches(box, true, true, true, true, -1, 0));
        root.SetActive(false);
        Assert.IsFalse(ColliderViewerWindow.Matches(box, true, true, false, true, -1, 0));
    }

    [Test]
    public void ColorSelectionIncludesChildrenOnlyWhenRequestedAndStaysInScene()
    {
        var root = ObjectInScene("Nhóm");
        var own = root.AddComponent<BoxCollider>();
        var child = ObjectInScene("Con");
        child.transform.SetParent(root.transform);
        child.SetActive(false);
        var nested = child.AddComponent<BoxCollider>();
        var unrelated = ObjectInScene("Ngoài nhóm").AddComponent<BoxCollider>();
        var direct = ColliderColorStore.Targets(scene, new Object[] { root }, false, -1, false, true, true);
        CollectionAssert.AreEquivalent(new Component[] { own }, direct);
        var all = ColliderColorStore.Targets(scene, new Object[] { root, child }, false, -1, true, true, true);
        CollectionAssert.AreEquivalent(new Component[] { own, nested }, all);
        CollectionAssert.DoesNotContain(all, unrelated);
    }

    [Test]
    public void ColorLayerTargetsUseExactMaskAndIncludeDisabledColliders()
    {
        var first = ObjectInScene(); first.layer = 8;
        var box = first.AddComponent<BoxCollider>(); box.enabled = false;
        var second = ObjectInScene(); second.layer = 9;
        var other = second.AddComponent<BoxCollider>();
        var result = ColliderColorStore.Targets(scene, new Object[0], true, 1 << 8, false, true, true);
        CollectionAssert.AreEquivalent(new Component[] { box }, result);
        CollectionAssert.DoesNotContain(result, other);
        Assert.AreEqual(0, ColliderColorStore.Targets(scene, new Object[0], true, 0, false, true, true).Length);
    }

    [Test]
    public void CustomColorsRemainIndependentSupportUndoAndReset()
    {
        var first = ObjectInScene().AddComponent<BoxCollider>();
        var second = ObjectInScene().AddComponent<BoxCollider>();
        var store = ColliderColorStore.instance;
        string original = EditorJsonUtility.ToJson(store);
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        try
        {
            store.Apply(new[] { first }, Color.red, false);
            Undo.IncrementCurrentGroup();
            store.Apply(new[] { second }, Color.blue, false);
            Assert.IsTrue(store.TryGet(first, out var red)); Assert.AreEqual(Color.red, red);
            Assert.IsTrue(store.TryGet(second, out var blue)); Assert.AreEqual(Color.blue, blue);
            Undo.PerformUndo();
            Assert.IsFalse(store.TryGet(second, out _));
            Assert.IsTrue(store.TryGet(first, out red)); Assert.AreEqual(Color.red, red);
            Undo.PerformRedo();
            Assert.IsTrue(store.TryGet(second, out blue)); Assert.AreEqual(Color.blue, blue);
            string saved = EditorJsonUtility.ToJson(store);
            store.Apply(new[] { first }, Color.white, true);
            Assert.IsFalse(store.TryGet(first, out _));
            Assert.IsTrue(store.TryGet(second, out _));
            EditorJsonUtility.FromJsonOverwrite(saved, store); store.Persist();
            Assert.IsTrue(store.TryGet(first, out red)); Assert.AreEqual(Color.red, red);
        }
        finally
        {
            Undo.RevertAllDownToGroup(group);
            EditorJsonUtility.FromJsonOverwrite(original, store); store.Persist();
        }
    }

    [Test]
    public void PerColliderSeeThroughPersistsAndResetsWithoutChangingOtherGroups()
    {
        var first = ObjectInScene().AddComponent<BoxCollider>();
        var second = ObjectInScene().AddComponent<BoxCollider>();
        var legacy = ObjectInScene().AddComponent<BoxCollider>();
        var store = ColliderColorStore.instance;
        string original = EditorJsonUtility.ToJson(store);
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        try
        {
            store.Apply(new[] { first }, Color.red, false, false);
            Undo.IncrementCurrentGroup();
            store.Apply(new[] { second }, Color.blue, false, true);
            Assert.IsFalse(store.SeeThroughFor(first, true));
            Assert.IsTrue(store.SeeThroughFor(second, false));
            Undo.PerformUndo();
            Assert.IsFalse(store.SeeThroughFor(second, false));
            Assert.IsFalse(store.SeeThroughFor(first, true));
            Undo.PerformRedo();
            Assert.IsTrue(store.SeeThroughFor(second, false));
            store.Apply(new[] { legacy }, Color.green, false);
            Assert.IsTrue(store.SeeThroughFor(legacy, true));
            Assert.IsFalse(store.SeeThroughFor(legacy, false));
            string saved = EditorJsonUtility.ToJson(store);
            EditorJsonUtility.FromJsonOverwrite(saved, store); store.Persist();
            Assert.IsFalse(store.SeeThroughFor(first, true));
            Assert.IsTrue(store.SeeThroughFor(second, false));
            store.Apply(new[] { first }, Color.white, true);
            Assert.IsTrue(store.SeeThroughFor(first, true));
            Assert.IsTrue(store.SeeThroughFor(second, false));
        }
        finally
        {
            Undo.RevertAllDownToGroup(group);
            EditorJsonUtility.FromJsonOverwrite(original, store); store.Persist();
        }
    }

    [Test]
    public void BoxWireUsesWorldCenterRotationAndAbsoluteScale()
    {
        var root = ObjectInScene();
        root.transform.position = new Vector3(4, 5, 6);
        root.transform.rotation = Quaternion.Euler(0, 45, 0);
        root.transform.localScale = new Vector3(-2, 3, 4);
        var box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(1, 0, 0);
        box.size = new Vector3(2, 2, 2);
        var lines = new List<Vector3>();
        Assert.IsTrue(ColliderWireGeometry.Build(box, lines, new Dictionary<Mesh, Vector3[]>()));
        Assert.AreEqual(24, lines.Count);
        var center = root.transform.TransformPoint(box.center);
        var inverse = Quaternion.Inverse(root.transform.rotation);
        foreach (var point in lines)
        {
            var local = inverse * (point - center);
            Assert.AreEqual(2, Mathf.Abs(local.x), 0.0001);
            Assert.AreEqual(3, Mathf.Abs(local.y), 0.0001);
            Assert.AreEqual(4, Mathf.Abs(local.z), 0.0001);
        }
    }

    [Test]
    public void CapsuleWireClampsHeightToDiameter()
    {
        var capsule = ObjectInScene().AddComponent<CapsuleCollider>();
        capsule.radius = 2;
        capsule.height = 1;
        var lines = new List<Vector3>();
        Assert.IsTrue(ColliderWireGeometry.Build(capsule, lines, new Dictionary<Mesh, Vector3[]>()));
        foreach (var point in lines) Assert.LessOrEqual(point.magnitude, 2.001f);
        Assert.IsTrue(lines.Exists(point => point.y > 1.99f));
    }

    [Test]
    public void PolygonWireRespectsOffsetAndInactiveObject()
    {
        var root = ObjectInScene();
        var polygon = root.AddComponent<PolygonCollider2D>();
        polygon.points = new[] { Vector2.zero, Vector2.right, Vector2.up };
        polygon.offset = new Vector2(2, 3);
        root.transform.position = new Vector3(10, 0, 0);
        root.SetActive(false);
        var lines = new List<Vector3>();
        Assert.IsTrue(ColliderWireGeometry.Build(polygon, lines, new Dictionary<Mesh, Vector3[]>()));
        Assert.AreEqual(6, lines.Count);
        Assert.AreEqual(new Vector3(12, 3, 0), lines[0]);
    }

    [Test]
    public void ConvexMeshUsesBoundsInsteadOfSourceTriangles()
    {
        var root = ObjectInScene();
        var mesh = new Mesh { vertices = new[] { Vector3.zero, Vector3.right, Vector3.up, Vector3.forward },
            triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 3, 1, 1, 3, 2 } };
        try
        {
            var collider = root.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            var lines = new List<Vector3>();
            var cache = new Dictionary<Mesh, Vector3[]>();
            Assert.IsTrue(ColliderWireGeometry.Build(collider, lines, cache));
            Assert.AreEqual(24, lines.Count);
            collider.convex = true;
            Assert.IsFalse(ColliderWireGeometry.Build(collider, lines, cache));
            Assert.AreEqual(24, lines.Count);
        }
        finally { Object.DestroyImmediate(mesh); }
    }
}
