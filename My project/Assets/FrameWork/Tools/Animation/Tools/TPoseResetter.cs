using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace FrameWork
{

    /// <summary>Restores the skeleton pose stored in a configured Humanoid Avatar.</summary>
    [DisallowMultipleComponent]
    public class TPoseResetter : MonoBehaviour
    {
        [Tooltip("Animator có Avatar Humanoid đã cấu hình T-pose. Để trống để tìm trên object này hoặc các object con.")]
        [SerializeField] private Animator targetAnimator;

        [FrameWork.Button]
        private void ResetToTPose()
        {
    #if UNITY_EDITOR
            if (Application.isPlaying)
            {
                Debug.LogWarning("Hãy thoát Play Mode trước khi reset T-pose.", this);
                return;
            }

            var animator = targetAnimator;
            if (!animator)
            {
                var candidates = GetComponentsInChildren<Animator>(true);
                if (candidates.Length != 1)
                {
                    Debug.LogError("Hãy gán Target Animator: cần xác định đúng một Animator của nhân vật.", this);
                    return;
                }

                animator = candidates[0];
            }

            var avatar = animator.avatar;
            if (!avatar || !avatar.isValid || !avatar.isHuman)
            {
                Debug.LogError("Cần Avatar Humanoid hợp lệ. Rig Generic không có T-pose Humanoid để khôi phục.", this);
                return;
            }

            var pose = avatar.humanDescription.skeleton;
            if (pose == null || pose.Length < 2)
            {
                Debug.LogError("Avatar không chứa skeleton pose. Hãy kiểm tra và reimport Avatar.", this);
                return;
            }

            // Limit matching to humanoid bones and their ancestors. Render meshes can
            // be renamed/replaced on a character without invalidating its skeleton.
            var skeleton = new HashSet<Transform>();
            for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
            {
                var bone = animator.GetBoneTransform((HumanBodyBones)i);
                while (bone && bone != animator.transform)
                {
                    skeleton.Add(bone);
                    bone = bone.parent;
                }
            }

            var lookup = new Dictionary<string, Transform>();
            var duplicateNames = new HashSet<string>();
            foreach (var bone in skeleton)
            {
                if (lookup.ContainsKey(bone.name))
                    duplicateNames.Add(bone.name);
                else
                    lookup.Add(bone.name, bone);
            }

            // Entry 0 describes the Avatar root. Preserve the scene object's placement,
            // rotation and scale even if its name differs from the imported model root.
            var targets = new List<Transform>();
            var poses = new List<SkeletonBone>();
            var matched = new HashSet<Transform>();
            for (int i = 1; i < pose.Length; i++)
            {
                string boneName = pose[i].name;
                if (string.IsNullOrEmpty(boneName) || !lookup.TryGetValue(boneName, out var bone))
                    continue;

                if (duplicateNames.Contains(boneName) || !matched.Add(bone))
                {
                    Debug.LogError("Không xác định được bone duy nhất trong skeleton: " + boneName +
                                   ". Chưa thay đổi pose.", this);
                    return;
                }

                targets.Add(bone);
                poses.Add(pose[i]);
            }

            if (targets.Count == 0 || matched.Count != skeleton.Count)
            {
                Debug.LogError("Avatar pose không khớp đủ các bone của Animator. Chưa thay đổi pose.", this);
                return;
            }

            Undo.RecordObjects(targets.ToArray(), "Reset Humanoid To T-Pose");
            for (int i = 0; i < targets.Count; i++)
            {
                var bone = targets[i];
                bone.localPosition = poses[i].position;
                bone.localRotation = poses[i].rotation;
                bone.localScale = poses[i].scale;
                PrefabUtility.RecordPrefabInstancePropertyModifications(bone);
            }

            EditorSceneManager.MarkSceneDirty(animator.gameObject.scene);
            SceneView.RepaintAll();
            Debug.Log("Đã khôi phục T-pose từ Avatar. Có thể dùng Ctrl+Z để hoàn tác.", this);
    #else
            Debug.LogWarning("TPoseResetter là công cụ dùng trong Unity Editor.", this);
    #endif
        }
    }

}
