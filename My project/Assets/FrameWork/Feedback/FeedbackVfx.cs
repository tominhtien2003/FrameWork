using UnityEngine;

namespace FrameWork
{
    /// <summary>Particle playback owned by Feedback. Pool leases prevent stale cleanup from stopping a reused effect.</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("FrameWork/Feedback VFX")]
    public sealed class FeedbackVfx : PoolItem
    {
        private ParticleSystem[] particles;
        private bool[] originalUnscaled;
        private ParticleSystemStopAction[] originalStopActions;
        private bool[] subEmitters;
        private bool hasExternalSubEmitters;
        private bool settingsHeld;
        private bool rented;
        private Transform poolParent;
        private Vector3 poolPosition, poolScale;
        private Quaternion poolRotation;

        public uint LeaseVersion { get; private set; }
        /// <summary>Changes on pool rent/return only; replaying particles cannot transfer a pool rental.</summary>
        public uint RentalVersion { get; private set; }
        public bool HasExternalSubEmitters { get { EnsureCache(); return hasExternalSubEmitters; } }
        public bool HasParticles
        {
            get
            {
                EnsureCache();
                foreach (var system in particles) if (system != null) return true;
                return false;
            }
        }

        public bool HasLoopingParticles
        {
            get
            {
                EnsureCache();
                foreach (var system in particles)
                    if (system != null && ActiveWithinRoot(system.transform) && system.main.loop) return true;
                return false;
            }
        }

        public bool IsAlive
        {
            get
            {
                EnsureCache();
                foreach (var system in particles)
                    if (system != null && system.IsAlive(true)) return true;
                return false;
            }
        }

        public override bool CanAutoReturn() => false;

        public override void OnInit()
        {
            poolParent = transform.parent;
            poolPosition = transform.localPosition;
            poolRotation = transform.localRotation;
            poolScale = transform.localScale;
            Stop();
            // Pool activation is separate from playback; an idle clone must not emit before Feedback positions it.
            foreach (var system in particles)
            {
                if (system == null) continue;
                var main = system.main;
                main.playOnAwake = false;
            }
        }

        public override void OnGet()
        {
            rented = true;
            AdvanceRental();
            AdvanceLease();
            Stop();
        }

        public override void OnReturn()
        {
            rented = false;
            AdvanceRental();
            AdvanceLease();
            Stop();
            if (poolParent != null)
            {
                transform.SetParent(poolParent, false);
                transform.localPosition = poolPosition;
                transform.localRotation = poolRotation;
                transform.localScale = poolScale;
            }
        }

        /// <summary>Clears the previous run, then starts all cached child systems. Capture LeaseVersion after this call.</summary>
        public void Play(bool useUnscaledTime)
        {
            Stop();
            AdvanceLease();
            CaptureSettings();
            foreach (var system in particles)
            {
                if (system == null) continue;
                var main = system.main;
                main.stopAction = ParticleSystemStopAction.None;
                main.useUnscaledTime = useUnscaledTime;
            }
            // Sub-emitters must be triggered by their parent, not started as standalone effects.
            for (int i = 0; i < particles.Length; i++)
                if (!subEmitters[i] && particles[i] != null && particles[i].gameObject.activeInHierarchy) particles[i].Play(false);
        }

        /// <summary>Stops and clears particles before restoring the original ParticleSystem settings.</summary>
        public void Stop()
        {
            EnsureCache();
            if (!settingsHeld) CaptureSettings();
            // Stop actions must remain disabled while clearing, including systems that were never played by this wrapper.
            foreach (var system in particles)
            {
                if (system == null) continue;
                var main = system.main;
                main.stopAction = ParticleSystemStopAction.None;
            }
            foreach (var system in particles)
                if (system != null) system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            for (int i = 0; i < particles.Length; i++)
            {
                if (particles[i] == null) continue;
                var main = particles[i].main;
                main.useUnscaledTime = originalUnscaled[i];
                main.stopAction = originalStopActions[i];
            }
            settingsHeld = false;
        }

        private void EnsureCache()
        {
            if (particles != null) return;
            particles = GetComponentsInChildren<ParticleSystem>(true);
            originalUnscaled = new bool[particles.Length];
            originalStopActions = new ParticleSystemStopAction[particles.Length];
            subEmitters = new bool[particles.Length];
            foreach (var system in particles)
            {
                if (system == null) continue;
                var module = system.subEmitters;
                for (int i = 0; i < module.subEmittersCount; i++)
                {
                    var subEmitter = module.GetSubEmitterSystem(i);
                    if (subEmitter == null) continue;
                    bool owned = false;
                    for (int index = 0; index < particles.Length; index++)
                        if (particles[index] == subEmitter) { subEmitters[index] = true; owned = true; }
                    if (!owned) hasExternalSubEmitters = true;
                }
            }
        }

        private void CaptureSettings()
        {
            EnsureCache();
            for (int i = 0; i < particles.Length; i++)
            {
                if (particles[i] == null) continue;
                var main = particles[i].main;
                originalUnscaled[i] = main.useUnscaledTime;
                originalStopActions[i] = main.stopAction;
            }
            settingsHeld = true;
        }

        private void AdvanceLease()
        {
            LeaseVersion = unchecked(LeaseVersion + 1);
            if (LeaseVersion == 0) LeaseVersion = 1;
        }

        private void AdvanceRental()
        {
            RentalVersion = unchecked(RentalVersion + 1);
            if (RentalVersion == 0) RentalVersion = 1;
        }

        private bool ActiveWithinRoot(Transform target)
        {
            // The wrapper root may be inactive before playback; only inactive descendants exclude a system.
            while (target != null && target != transform)
            {
                if (!target.gameObject.activeSelf) return false;
                target = target.parent;
            }
            return target == transform;
        }

        private void OnDisable()
        {
            if (!Application.isPlaying) return;
            if (rented && OwnerPool != null)
            {
                rented = false;
                OwnerPool.Return(this);
            }
            else Stop();
        }

        private void OnDestroy()
        {
            if (Application.isPlaying) Stop();
        }
    }
}
