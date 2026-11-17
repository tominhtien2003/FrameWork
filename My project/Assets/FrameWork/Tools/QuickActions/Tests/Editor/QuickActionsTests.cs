using FrameWork;
using System.Collections;
using System.IO;
using System.Reflection;
using FrameWork.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class QuickActionsTests
{
    private Scene scene;
    private string folder;
    private UnityEngine.Object previousSelection;

    [SetUp]
    public void SetUp()
    {
        previousSelection = Selection.activeObject;
        scene = EditorSceneManager.NewPreviewScene();
        folder = AssetDatabase.GenerateUniqueAssetPath("Assets/QuickActionsTests");
        AssetDatabase.CreateFolder("Assets", Path.GetFileName(folder));
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var window in Resources.FindObjectsOfTypeAll<FieldInspectorWindow>()) window.Close();
        foreach (var window in Resources.FindObjectsOfTypeAll<QuickActionsWindow>()) window.Close();
        if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
        AssetDatabase.DeleteAsset(folder);
        Selection.activeObject = previousSelection;
    }

    private GameObject Create()
    {
        var target = new GameObject("Quick Actions Target");
        SceneManager.MoveGameObjectToScene(target, scene);
        return target;
    }

    [Test]
    public void ContextDistinguishesSceneComponentAssetAndFolder()
    {
        var target = Create();
        Assert.AreEqual(QuickActionsWindow.ContextKind.None, QuickActionsWindow.Classify(null));
        Assert.AreEqual(QuickActionsWindow.ContextKind.SceneObject, QuickActionsWindow.Classify(target));
        Assert.AreEqual(QuickActionsWindow.ContextKind.SceneObject, QuickActionsWindow.Classify(target.transform));
        AssetDatabase.CreateAsset(new Texture2D(1, 1), folder + "/Texture.asset");
        Assert.AreEqual(QuickActionsWindow.ContextKind.Asset, QuickActionsWindow.Classify(AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/Texture.asset")));
        Assert.AreEqual(QuickActionsWindow.ContextKind.Folder, QuickActionsWindow.Classify(AssetDatabase.LoadAssetAtPath<DefaultAsset>(folder)));
    }

    [Test]
    public void FieldInspectorKeepsExactComponentWhenTypesAreDuplicated()
    {
        var target = Create();
        var first = target.AddComponent<BoxCollider>();
        var second = target.AddComponent<BoxCollider>();
        second.size = Vector3.one * 3;
        var window = FieldInspectorWindow.ShowFor(second, "m_Size");
        Assert.AreEqual(second, window.InspectedObject);
        Assert.AreEqual("m_Size", window.PropertyPath);
        Assert.AreEqual(second, Selection.activeObject);
        using (var serialized = new SerializedObject(window.InspectedObject))
            Assert.AreEqual(Vector3.one * 3, serialized.FindProperty(window.PropertyPath).vector3Value);
        Assert.AreEqual(Vector3.one, first.size);
    }

    [UnityTest]
    public IEnumerator ArrayFieldAndQuickActionsCanRepaintWithoutChangingValues()
    {
        var target = Create();
        var renderer = target.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = new Material[] { null, null };
        var window = FieldInspectorWindow.ShowFor(renderer, "m_Materials.Array.data[1]");
        QuickActionsWindow.Open();
        window.Repaint(); yield return null;
        window.Repaint(); yield return null;
        Assert.AreEqual(renderer, window.InspectedObject);
        Assert.AreEqual("m_Materials.Array.data[1]", window.PropertyPath);
        Assert.AreEqual(2, renderer.sharedMaterials.Length);
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void AssetSizeAndReferenceEntryPointsReceiveTargetImmediately()
    {
        string path = folder + "/Texture.asset";
        AssetDatabase.CreateAsset(new Texture2D(1, 1), path);
        var asset = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        AssetSizeViewerWindow.OpenFor(asset);
        var sizes = EditorWindow.GetWindow<AssetSizeViewerWindow>();
        ReferenceFinderWindow.OpenFor(asset);
        var references = EditorWindow.GetWindow<ReferenceFinderWindow>();
        try
        {
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            Assert.AreEqual(path, typeof(AssetSizeViewerWindow).GetField("search", flags).GetValue(sizes));
            Assert.AreEqual(asset, typeof(ReferenceFinderWindow).GetField("target", flags).GetValue(references));
            Assert.IsTrue((bool)typeof(ReferenceFinderWindow).GetField("currentSceneOnly", flags).GetValue(references));
        }
        finally { sizes.Close(); references.Close(); }
    }

    [Test]
    public void DestroyedFieldTargetDoesNotRedirectToAnotherComponent()
    {
        var target = Create();
        var collider = target.AddComponent<BoxCollider>();
        var window = FieldInspectorWindow.ShowFor(collider, "m_Size");
        Object.DestroyImmediate(collider);
        Assert.IsTrue(window.InspectedObject == null);
        Assert.AreEqual("m_Size", window.PropertyPath);
    }
}
