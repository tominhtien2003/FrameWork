using FrameWork;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class BoneBinderTests
{
    [Test]
    public void BindSupportsUndoWithoutChangingTheSourceMesh()
    {
        var scene = EditorSceneManager.NewPreviewScene();
        var root = new GameObject("Kiểm thử bind bone");
        SceneManager.MoveGameObjectToScene(root, scene);
        var mesh = new Mesh { bindposes = new[] { Matrix4x4.identity } };
        Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
        try
        {
            var old = new GameObject("Hip").transform; old.SetParent(root.transform);
            var skeleton = new GameObject("Skeleton").transform; skeleton.SetParent(root.transform);
            var replacement = new GameObject("Hip").transform; replacement.SetParent(skeleton);
            var renderer = root.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = mesh; renderer.bones = new[] { old }; renderer.rootBone = old;
            var binder = root.AddComponent<BoneBinder>();
            binder.skinnedMeshRenderer = renderer; binder.skeleton = skeleton;
            Assert.IsTrue(binder.TryBind());
            Assert.AreEqual(replacement, renderer.bones[0]);
            Assert.AreEqual(replacement, renderer.rootBone);
            Undo.FlushUndoRecordObjects(); Undo.CollapseUndoOperations(group); Undo.PerformUndo();
            Assert.AreEqual(old, renderer.bones[0]); Assert.AreEqual(old, renderer.rootBone);
            Assert.AreEqual(mesh, renderer.sharedMesh);
        }
        finally
        {
            Undo.RevertAllDownToGroup(group);
            EditorSceneManager.ClosePreviewScene(scene);
            Object.DestroyImmediate(mesh);
        }
    }
}
