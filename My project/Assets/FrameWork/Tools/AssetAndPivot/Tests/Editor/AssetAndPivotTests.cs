using FrameWork;
using System;
using System.Collections;
using System.IO;
using FrameWork.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public sealed class AssetAndPivotTests
{
    private Scene scene;
    private string folder;

    [SetUp]
    public void SetUp()
    {
        scene = EditorSceneManager.NewPreviewScene();
        folder = AssetDatabase.GenerateUniqueAssetPath("Assets/AssetAndPivotTests");
        AssetDatabase.CreateFolder("Assets", Path.GetFileName(folder));
    }

    [TearDown]
    public void TearDown()
    {
        if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
        if (!string.IsNullOrEmpty(folder)) AssetDatabase.DeleteAsset(folder);
    }

    private GameObject Create(string name = "Model")
    {
        var target = new GameObject(name);
        SceneManager.MoveGameObjectToScene(target, scene);
        return target;
    }

    [Test]
    public void SourceSizeMatchesFileAndMemoryStartsUnmeasured()
    {
        string path = folder + "/Texture.asset";
        AssetDatabase.CreateAsset(new Texture2D(16, 16), path);
        AssetDatabase.SaveAssets();
        var item = AssetSizeViewerWindow.ReadItem(path);
        Assert.AreEqual("Texture", item.Kind);
        Assert.AreEqual(new FileInfo(path).Length, item.SourceBytes);
        Assert.AreEqual(-1, item.MemoryBytes);
    }

    [Test]
    public void FolderScopeExcludesSiblingFoldersAndMetadata()
    {
        AssetDatabase.CreateFolder(folder, "A");
        AssetDatabase.CreateFolder(folder, "AB");
        AssetDatabase.CreateAsset(new Texture2D(1, 1), folder + "/A/Inside.asset");
        AssetDatabase.CreateAsset(new Texture2D(1, 1), folder + "/AB/Outside.asset");
        var paths = AssetSizeViewerWindow.CandidatePaths(folder + "/A");
        CollectionAssert.AreEquivalent(new[] { folder + "/A/Inside.asset" }, paths);
    }

    [Test]
    public void MemoryMeasurementSupportsTexturesAndRejectsText()
    {
        string texture = folder + "/Texture.asset";
        AssetDatabase.CreateAsset(new Texture2D(16, 16), texture);
        Assert.Greater(AssetSizeViewerWindow.Measure(texture), 0);
        string text = folder + "/Note.txt";
        File.WriteAllText(text, "Nội dung kiểm thử");
        AssetDatabase.ImportAsset(text, ImportAssetOptions.ForceSynchronousImport);
        Assert.AreEqual(-1, AssetSizeViewerWindow.Measure(text));
    }

    [Test]
    public void CsvEscapesPathsAndLeavesUnknownMemoryEmpty()
    {
        var item = new AssetSizeViewerWindow.Item { Path = "Assets/a,\"b.asset", Kind = "Other", SourceBytes = 123 };
        string csv = AssetSizeViewerWindow.Csv(new[] { item });
        StringAssert.Contains("\"Assets/a,\"\"b.asset\",Other,123,\n", csv);
        Assert.AreEqual("—", AssetSizeViewerWindow.Format(-1));
    }

    [Test]
    public void SelectionDoesNotWrapChildrenTwice()
    {
        var parent = Create("Parent");
        var child = Create("Child"); child.transform.SetParent(parent.transform);
        CollectionAssert.AreEquivalent(new[] { parent }, PivotWrapperWindow.SelectedRoots(new[] { parent, child, parent }));
    }

    [Test]
    public void WrapperPreservesCompleteWorldMatrixUnderScaledRotatedParent()
    {
        var parent = Create("Parent");
        parent.transform.position = new Vector3(3, 4, 5);
        parent.transform.rotation = Quaternion.Euler(13, 37, 21);
        parent.transform.localScale = new Vector3(2, 3, -1);
        var target = Create(); target.transform.SetParent(parent.transform, false);
        target.transform.localPosition = new Vector3(2, -1, 4);
        target.transform.localRotation = Quaternion.Euler(32, 11, 27);
        target.transform.localScale = new Vector3(0.5f, 2, 1.5f);
        var before = target.transform.localToWorldMatrix;
        var pivot = new Vector3(7, -3, 2);
        var wrapper = PivotWrapperWindow.Wrap(target, pivot, "_Pivot");
        Assert.AreEqual(parent.transform, wrapper.transform.parent);
        Assert.Less(Vector3.Distance(pivot, wrapper.transform.position), 0.0001f);
        Assert.AreEqual(Vector3.one, wrapper.transform.localScale);
        for (int index = 0; index < 16; index++) Assert.AreEqual(before[index], target.transform.localToWorldMatrix[index], 0.0001);
    }

    [Test]
    public void WrapperUndoRestoresParentAndSibling()
    {
        var parent = Create("Parent");
        var target = Create(); target.transform.SetParent(parent.transform, false);
        target.transform.localPosition = new Vector3(1, 2, 3);
        var sibling = Create("Sibling"); sibling.transform.SetParent(parent.transform, false);
        int index = target.transform.GetSiblingIndex();
        Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
        try
        {
            var wrapper = PivotWrapperWindow.Wrap(target, Vector3.zero, "_Pivot");
            Assert.AreEqual(index, wrapper.transform.GetSiblingIndex());
            Undo.FlushUndoRecordObjects();
            Undo.CollapseUndoOperations(group);
            Undo.PerformUndo();
            Assert.IsTrue(wrapper == null);
            Assert.AreEqual(parent.transform, target.transform.parent);
            Assert.AreEqual(index, target.transform.GetSiblingIndex());
            Assert.AreEqual(new Vector3(1, 2, 3), target.transform.localPosition);
            Undo.PerformRedo();
            Assert.AreEqual("Model_Pivot", target.transform.parent.name);
        }
        finally { Undo.RevertAllDownToGroup(group); }
    }

    [Test]
    public void BoundsPresetUsesRendererAndCustomOffsetUsesLocalSpace()
    {
        var target = GameObject.CreatePrimitive(PrimitiveType.Cube);
        SceneManager.MoveGameObjectToScene(target, scene);
        target.transform.position = new Vector3(2, 3, 4);
        target.transform.localScale = new Vector3(2, 4, 6);
        Assert.AreEqual(new Vector3(2, 1, 4), PivotWrapperWindow.PivotFor(target, PivotWrapperWindow.PivotMode.Bottom, Vector3.zero, true));
        Assert.AreEqual(new Vector3(2, 3, 4), PivotWrapperWindow.PivotFor(target, PivotWrapperWindow.PivotMode.Center, Vector3.zero, true));
        Assert.AreEqual(new Vector3(4, 3, 4), PivotWrapperWindow.PivotFor(target, PivotWrapperWindow.PivotMode.CustomOffset, Vector3.right, true));
    }

    [Test]
    public void InvalidUiAndPrefabChildCannotBeWrapped()
    {
        var ui = new GameObject("UI", typeof(RectTransform));
        SceneManager.MoveGameObjectToScene(ui, scene);
        Assert.IsNotNull(PivotWrapperWindow.InvalidReason(ui));
        var parent = Create("Prefab");
        var child = Create("Child"); child.transform.SetParent(parent.transform, false);
        string path = folder + "/Model.prefab";
        PrefabUtility.SaveAsPrefabAsset(parent, path);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), scene);
        Assert.IsNull(PivotWrapperWindow.InvalidReason(instance));
        Assert.IsNotNull(PivotWrapperWindow.InvalidReason(instance.transform.GetChild(0).gameObject));
    }

    [Test]
    public void ZeroScaleParentIsRejectedBeforeHierarchyChanges()
    {
        var parent = Create("Parent"); parent.transform.localScale = new Vector3(0, 1, 1);
        var target = Create(); target.transform.SetParent(parent.transform, false);
        Assert.Throws<InvalidOperationException>(() => PivotWrapperWindow.Wrap(target, Vector3.zero, "_Pivot"));
        Assert.AreEqual(parent.transform, target.transform.parent);
        Assert.AreEqual(1, parent.transform.childCount);
    }

    [UnityTest]
    public IEnumerator BothWindowsCanOpenAndRepaint()
    {
        var sizes = EditorWindow.GetWindow<AssetSizeViewerWindow>();
        var pivots = EditorWindow.GetWindow<PivotWrapperWindow>();
        try
        {
            sizes.Show(); sizes.Repaint(); pivots.Show(); pivots.Repaint();
            yield return null;
            sizes.Repaint(); pivots.Repaint();
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }
        finally { sizes.Close(); pivots.Close(); }
    }
}
