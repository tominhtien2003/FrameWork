#if FRAMEWORK_SPINE
using System;
using Spine;
using Spine.Unity;
using UnityEngine;

namespace FrameWork
{
    [DisallowMultipleComponent]
    public class SpineAnimationBase : MonoBehaviour
    {
        private const int TrackIndex = 0;

        [SerializeField] private SkeletonAnimation skeletonAnimation;
        [SerializeField] private SkeletonGraphic skeletonGraphic;

        protected Spine.AnimationState AnimationState { get; private set; }
        protected Skeleton Skeleton { get; private set; }
        public bool IsInitialized => AnimationState != null && Skeleton != null;

        private TrackEntry completionEntry;
        private Action completion;

        public virtual bool Initialize()
        {
            return InitializeRenderer(null);
        }

        public virtual bool SetSkeletonDataAsset(SkeletonDataAsset asset)
        {
            if (asset == null || asset.GetSkeletonData(true) == null)
                return Warn("SkeletonDataAsset is missing or invalid.");

            return InitializeRenderer(asset);
        }

        private bool InitializeRenderer(SkeletonDataAsset replacement)
        {
            DetachCompletion();
            AnimationState = null;
            Skeleton = null;

            if ((skeletonAnimation == null) == (skeletonGraphic == null))
                return Warn("Assign exactly one SkeletonAnimation or SkeletonGraphic.");

            bool overwrite = replacement != null;
            if (skeletonAnimation != null)
            {
                if (overwrite)
                    skeletonAnimation.skeletonDataAsset = replacement;

                skeletonAnimation.Initialize(overwrite);
                AnimationState = skeletonAnimation.AnimationState;
                Skeleton = skeletonAnimation.Skeleton;
            }
            else
            {
                if (overwrite)
                {
                    skeletonGraphic.Clear();
                    skeletonGraphic.skeletonDataAsset = replacement;
                }

                skeletonGraphic.Initialize(overwrite);
                if (skeletonGraphic.IsValid)
                {
                    AnimationState = skeletonGraphic.AnimationState;
                    Skeleton = skeletonGraphic.Skeleton;
                }
            }

            return IsInitialized || Warn("Spine renderer could not be initialized.");
        }

        public virtual bool SetupSkin(string skinName)
        {
            if (!IsInitialized)
                return Warn("Initialize the Spine renderer before setting a skin.");

            Skin skin = string.IsNullOrWhiteSpace(skinName) ? null : Skeleton.Data.FindSkin(skinName);
            if (skin == null)
                return Warn($"Skin '{skinName}' was not found.");

            Skeleton.SetSkin(skin);
            Skeleton.SetSlotsToSetupPose();
            return true;
        }

        public virtual TrackEntry PlayAnim(string animationName, bool loop, bool forceRestart = false,
            Action onComplete = null)
        {
            if (!IsInitialized)
            {
                Warn("Initialize the Spine renderer before playing an animation.");
                return null;
            }

            var animation = string.IsNullOrWhiteSpace(animationName) ? null : Skeleton.Data.FindAnimation(animationName);
            if (animation == null)
            {
                Warn($"Animation '{animationName}' was not found.");
                return null;
            }

            var entry = AnimationState.GetCurrent(TrackIndex);
            if (forceRestart || entry == null || entry.Animation != animation || entry.Loop != loop ||
                (!loop && entry.IsComplete))
            {
                DetachCompletion();
                if (forceRestart)
                    Skeleton.SetToSetupPose();

                entry = AnimationState.SetAnimation(TrackIndex, animation, loop);
                if (forceRestart)
                    entry.MixDuration = 0f;
            }

            if (!loop && onComplete != null && isActiveAndEnabled)
            {
                if (completionEntry != entry)
                {
                    DetachCompletion();
                    completionEntry = entry;
                    entry.Complete += OnComplete;
                    entry.Interrupt += OnInterrupted;
                    entry.Dispose += OnInterrupted;
                }

                // A repeated request for the same entry must not deliver the same callback twice.
                completion -= onComplete;
                completion += onComplete;
            }

            return entry;
        }

        public virtual void StopAnim(bool resetToSetupPose = false)
        {
            DetachCompletion();
            if (!IsInitialized)
                return;

            var skeleton = Skeleton;
            if (resetToSetupPose)
                skeleton.SetToSetupPose();

            AnimationState.ClearTrack(TrackIndex);
        }

        public virtual void Release()
        {
            DetachCompletion();
            AnimationState = null;
            Skeleton = null;
        }

        protected virtual void OnDisable() => DetachCompletion();

        private void OnComplete(TrackEntry entry)
        {
            if (completionEntry != entry)
                return;

            var callback = completion;
            DetachCompletion();
            if (!entry.Loop)
                callback?.Invoke();
        }

        private void OnInterrupted(TrackEntry entry)
        {
            if (completionEntry == entry)
                DetachCompletion();
        }

        private void DetachCompletion()
        {
            if (completionEntry != null)
            {
                completionEntry.Complete -= OnComplete;
                completionEntry.Interrupt -= OnInterrupted;
                completionEntry.Dispose -= OnInterrupted;
            }

            completionEntry = null;
            completion = null;
        }

        private bool Warn(string message)
        {
            Debug.LogWarning(message, this);
            return false;
        }
    }
}
#endif
