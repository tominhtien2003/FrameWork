using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace FrameWork
{

    public class BoneBinder : MonoBehaviour
    {
        public SkinnedMeshRenderer skinnedMeshRenderer;
        public Transform skeleton;

        [FrameWork.Button]
        private void Bind()
        {
            if (TryBind())
            {
    #if UNITY_EDITOR
                Debug.Log("Đã gán bone sang skeleton.", this);
    #endif
            }
        }

        // Mesh và skeleton đích phải dùng rig/bind pose tương thích.
        // Chỉ cập nhật renderer sau khi toàn bộ dữ liệu đã được kiểm tra.
        public bool TryBind()
        {
            if (!skinnedMeshRenderer || !skeleton)
            {
                return Fail("Hãy gán SkinnedMeshRenderer và Skeleton.");
            }

            var mesh = skinnedMeshRenderer.sharedMesh;
            if (!mesh)
                return Fail("SkinnedMeshRenderer chưa có mesh.");

            var oldBones = skinnedMeshRenderer.bones;
            if (oldBones.Length == 0)
                return Fail("Mesh không có bones.");

            if (mesh.bindposes.Length != oldBones.Length)
                return Fail("Số bindposes không khớp với số bones của renderer.");

            var lookup = new Dictionary<string, Transform>();

            foreach (var bone in skeleton.GetComponentsInChildren<Transform>(true))
            {
                if (lookup.ContainsKey(bone.name))
                {
                    return Fail("Tên bone bị trùng: " + bone.name);
                }

                lookup.Add(bone.name, bone);
            }

            var sourceNames = new HashSet<string>();
            var newBones = new Transform[oldBones.Length];

            for (int i = 0; i < oldBones.Length; i++)
            {
                if (oldBones[i] && !sourceNames.Add(oldBones[i].name))
                    return Fail("Tên bone nguồn bị trùng: " + oldBones[i].name);
                if (!oldBones[i] || !lookup.TryGetValue(oldBones[i].name, out newBones[i]))
                {
                    return Fail("Không tìm thấy bone tương ứng: " + (oldBones[i] ? oldBones[i].name : $"phần tử {i}"));
                }
            }

            var oldRootBone = skinnedMeshRenderer.rootBone;
            Transform newRootBone = null;
            if (oldRootBone && !lookup.TryGetValue(oldRootBone.name, out newRootBone))
                return Fail("Không tìm thấy rootBone tương ứng: " + oldRootBone.name);

    #if UNITY_EDITOR
            if (!Application.isPlaying) Undo.RecordObject(skinnedMeshRenderer, "Gán bone sang skeleton");
    #endif
            skinnedMeshRenderer.bones = newBones;
            // Giữ null nếu renderer gốc không chỉ định rootBone.
            skinnedMeshRenderer.rootBone = newRootBone;
    #if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(skinnedMeshRenderer);
                if (skinnedMeshRenderer.gameObject.scene.IsValid()) EditorSceneManager.MarkSceneDirty(skinnedMeshRenderer.gameObject.scene);
            }
    #endif
            return true;
        }

        private bool Fail(string message)
        {
            #if UNITY_EDITOR
            Debug.LogError(message, this);
            #endif
            return false;
        }
    }

}
