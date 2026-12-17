using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Object = UnityEngine.Object;

namespace FrameWork
{
    /// <summary>Inspector-authored feedback. Each accepted Play owns its delayed entries and effect handles.</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("FrameWork/Feedback")]
    public sealed class Feedback : MonoBehaviour
    {
        [Tooltip("Manual: gọi Play từ code hoặc UnityEvent. OnEnable: chạy mỗi lần bật. Start: chạy một lần khi bắt đầu hoạt động.")]
        [SerializeField] private FeedbackTrigger trigger;
        [Tooltip("Khi còn entry chờ hoặc hiệu ứng đang chạy: Ignore bỏ qua Play mới; Restart dừng lượt cũ rồi chạy lại.")]
        [SerializeField] private FeedbackReplay replayBehaviour = FeedbackReplay.Restart;
        [Min(0), Tooltip("Khoảng cách tối thiểu giữa hai Play được chấp nhận, tính bằng giây thực. Lệnh bị cooldown từ chối không dừng lượt hiện tại.")]
        [SerializeField] private float cooldown;
        [Tooltip("Áp dụng cho Delay và thời lượng VFX. Bật để chạy khi Time.timeScale = 0. Âm thanh và rung không phụ thuộc timeScale; TweenAnimator dùng cấu hình riêng.")]
        [SerializeField] private bool useUnscaledTime = true;
        [Tooltip("Danh sách phản hồi. Delay tính từ đầu lượt; các entry cùng Delay chạy theo thứ tự danh sách trong cùng frame. Entry lỗi bị bỏ qua.")]
        [SerializeField] private List<FeedbackEntry> entries = new List<FeedbackEntry>();
        [Tooltip("Gọi sau khi mọi entry và hiệu ứng của lượt này kết thúc. Không gọi khi Stop/disable/Restart. UnityEvent đã chạy không được hoàn tác.")]
        [SerializeField] private UnityEvent onComplete = new UnityEvent();

        [Tooltip("Khi được gán, preset thay thế danh sách Entries cục bộ cho lượt Play tiếp theo.")]
        [SerializeField] private FeedbackPreset preset;
        public FeedbackPreset Preset { get => preset; set => preset = value; }
        public IReadOnlyList<FeedbackEntry> EffectiveEntries => preset != null ? preset.Entries : entries;

        private readonly List<PendingEntry> pending = new List<PendingEntry>();
        private readonly List<PendingEntry> slots = new List<PendingEntry>();
        private List<OwnedEffect> releasing = new List<OwnedEffect>();
        private List<OwnedEffect> active = new List<OwnedEffect>();
        private bool running, dispatching, stopping, unscaled;
        private double started, lastAccepted = double.NegativeInfinity;
        private uint version;

        // Shared scene objects cannot be controlled by two Feedback instances at the same time.
        private static readonly Dictionary<Object, OwnedEffect> leases = new Dictionary<Object, OwnedEffect>();
        public bool IsPlaying => running;
        private int nextPending;
        public int PendingCount => pending.Count - nextPending;
        public int ActiveCount => active.Count;

        private sealed class PendingEntry
        {
            public readonly FeedbackEntry Data = new FeedbackEntry();
            public OwnedEffect Effect;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLeases() => leases.Clear();

        private void OnEnable()
        {
            if (Application.isPlaying && trigger == FeedbackTrigger.OnEnable) Play();
        }

        private void Start()
        {
            if (Application.isPlaying && trigger == FeedbackTrigger.Start) Play();
        }

        [FrameWork.Button("Play")]
        public void Play() => TryPlay();

        /// <summary>Returns false when disabled, cooling down, already running with Ignore, or invoked recursively.</summary>
        public bool TryPlay()
        {
            if (!Application.isPlaying || !isActiveAndEnabled || stopping || dispatching) return false;
            double now = Time.unscaledTimeAsDouble;
            if (!Finite(cooldown) || cooldown < 0 || (uint)replayBehaviour > (uint)FeedbackReplay.Restart)
            {
                Warn(null, "Cooldown hoặc Replay Behaviour không hợp lệ.");
                return false;
            }
            if ((running && replayBehaviour == FeedbackReplay.Ignore) || now - lastAccepted < cooldown) return false;
            Stop();
            // Releasing an old placed object may invoke user code that disables or destroys this owner.
            if (this == null || !Application.isPlaying || !isActiveAndEnabled) return false;
            unscaled = useUnscaledTime;
            var source = preset != null ? preset.Entries : entries;
            if (source != null)
                foreach (var entry in source)
                {
                    if (entry == null || !entry.Enabled) continue;
                    string error = Validate(entry);
                    if (error != null) { Warn(entry, error); continue; }
                    // Stop has released all effects before we reuse their slots.
                    if (pending.Count == slots.Count) slots.Add(new PendingEntry());
                    var slot = slots[pending.Count];
                    if (slot.Data.Type != entry.Type) slot.Effect = null;
                    slot.Data.CopyFrom(entry);
                    int index = pending.Count;
                    while (index > 0 && pending[index - 1].Data.Delay > entry.Delay) index--;
                    pending.Insert(index, slot);
                }
            if (pending.Count == 0) return false;
            started = Now;
            lastAccepted = now;
            running = true;
            Dispatch(0);
            return true;
        }

        [FrameWork.Button("Stop")]
        public void Stop()
        {
            if (stopping) return;
            version = unchecked(version + 1);
            running = false;
            pending.Clear();
            nextPending = 0;
            if (active.Count == 0) return;
            // Detach before callbacks: disabling a placed object may invoke Feedback.Stop again.
            (active, releasing) = (releasing, active);
            stopping = true;
            try
            {
                foreach (var effect in releasing) Release(effect);
            }
            finally { releasing.Clear(); stopping = false; }
        }

        private double Now => unscaled ? Time.unscaledTimeAsDouble : Time.timeAsDouble;

        private void Update()
        {
            if (running) Dispatch(Now - started);
        }

        private void Dispatch(double elapsed)
        {
            if (dispatching) return;
            uint request = version;
            dispatching = true;
            try
            {
                while (PendingCount > 0 && request == version && running)
                {
                    var slot = pending[nextPending];
                    var entry = slot.Data;
                    if (elapsed < entry.Delay) break;
                    nextPending++;
                    OwnedEffect effect = null;
                    try
                    {
                        effect = slot.Effect ??= CreateEffect(entry);
                        if (effect != null && !effect.Begin(this, entry, Now))
                        {
                            Release(effect);
                            effect = null;
                        }
                    }
                    catch (Exception exception)
                    {
                        Release(effect);
                        effect = null;
                        Debug.LogException(exception, this);
                    }
                    if (effect != null)
                    {
                        if (request == version && running && isActiveAndEnabled) active.Add(effect);
                        else Release(effect);
                    }
                }
                for (int i = active.Count - 1; i >= 0 && request == version && running; i--)
                {
                    var effect = active[i];
                    bool complete;
                    try { complete = effect.IsComplete(Now); }
                    catch (Exception exception) { Debug.LogException(exception, this); complete = true; }
                    if (!complete) continue;
                    active.RemoveAt(i);
                    Release(effect);
                }
                if (request == version && running && PendingCount == 0 && active.Count == 0)
                {
                    running = false;
                    onComplete?.Invoke();
                }
            }
            finally { dispatching = false; }
        }

        private OwnedEffect CreateEffect(FeedbackEntry entry)
        {
            switch (entry.Type)
            {
                case FeedbackType.Audio: return new AudioEffect();
                case FeedbackType.Tween: return new TweenEffect();
                case FeedbackType.Vfx: return new VfxEffect();
                case FeedbackType.Haptic:
                    switch (entry.Haptic)
                    {
                        case FeedbackHaptic.Light: HapticManager.Light(); break;
                        case FeedbackHaptic.Medium: HapticManager.Medium(); break;
                        case FeedbackHaptic.Heavy: HapticManager.Heavy(); break;
                    }
                    return null;
                default: entry.Action?.Invoke(); return null;
            }
        }

        private void Release(OwnedEffect effect)
        {
            if (effect == null) return;
            try { effect.Stop(); }
            catch (Exception exception) { Debug.LogException(exception, this); }
        }

        private string Validate(FeedbackEntry entry)
        {
            if (!Finite(entry.Delay) || entry.Delay < 0 || (uint)entry.Type > (uint)FeedbackType.Event)
                return "Type hoặc Delay không hợp lệ.";
            switch (entry.Type)
            {
                case FeedbackType.Audio:
                    if (entry.Clip == null || !Finite(entry.Volume) || entry.Volume < 0 || entry.Volume > 1 ||
                        !Finite(entry.Pitch) || entry.Pitch < 0.01f || entry.Pitch > 3) return "Audio cần Clip, Volume 0..1 và Pitch 0.01..3.";
                    break;
                case FeedbackType.Tween:
                    if (entry.Tween == null) return "Chưa gán TweenAnimator.";
                    break;
                case FeedbackType.Haptic:
                    if ((uint)entry.Haptic > (uint)FeedbackHaptic.Heavy) return "Mức rung không hợp lệ.";
                    break;
                case FeedbackType.Vfx:
                    if ((uint)entry.VfxMode > (uint)FeedbackVfxMode.Placed || (uint)entry.EndMode > (uint)FeedbackVfxEnd.Duration ||
                        (uint)entry.PlacedMode > (uint)FeedbackPlacedMode.SetActive) return "Chế độ VFX không hợp lệ.";
                    if (!Finite(entry.Duration) || entry.Duration <= 0 || !Finite(entry.MaxLifetime) || entry.MaxLifetime <= 0 ||
                        !Finite(entry.PositionOffset) || !Finite(entry.RotationOffset)) return "VFX cần thời lượng dương, hữu hạn và offset hợp lệ.";
                    if (entry.VfxMode == FeedbackVfxMode.Instantiate && (entry.Prefab == null || entry.Prefab.gameObject.scene.IsValid()))
                        return "Instantiate cần prefab asset có FeedbackVfx, không dùng scene object.";
                    if (entry.VfxMode == FeedbackVfxMode.Pool && entry.Pool == null) return "Chưa gán FeedbackVfxPool.";
                    if (entry.VfxMode == FeedbackVfxMode.Placed)
                    {
                        if (entry.PlacedMode == FeedbackPlacedMode.PlayParticles &&
                            (entry.PlacedVfx == null || !entry.PlacedVfx.gameObject.scene.IsValid())) return "Chưa gán FeedbackVfx đặt sẵn trong scene.";
                        if (entry.PlacedMode == FeedbackPlacedMode.SetActive)
                        {
                            if (entry.PlacedObject == null || !entry.PlacedObject.scene.IsValid()) return "Chưa gán GameObject đặt sẵn trong scene.";
                            if (transform.IsChildOf(entry.PlacedObject.transform)) return "Placed Object không được là chính Feedback hoặc object cha của nó.";
                        }
                    }
                    break;
            }
            return null;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool Finite(Vector3 value) => Finite(value.x) && Finite(value.y) && Finite(value.z);

        private void Warn(FeedbackEntry entry, string message)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            string label = entry == null ? name : string.IsNullOrEmpty(entry.Label) ? entry.Type.ToString() : entry.Label;
            Debug.LogWarning("Feedback [" + label + "]: " + message, this);
#endif
        }

        private void OnDisable() => Stop();
        private void OnDestroy() => Stop();

        private abstract class OwnedEffect
        {
            protected Object resource;
            protected bool Acquire(Object target)
            {
                if (target == null || leases.ContainsKey(target)) return false;
                resource = target;
                leases.Add(target, this);
                return true;
            }
            protected bool Owns => !ReferenceEquals(resource, null) && leases.TryGetValue(resource, out var owner) && ReferenceEquals(owner, this);
            protected void ReleaseLease()
            {
                if (Owns) leases.Remove(resource);
                resource = null;
            }
            public abstract bool Begin(Feedback owner, FeedbackEntry entry, double now);
            public abstract bool IsComplete(double now);
            public abstract void Stop();
        }

        private sealed class AudioEffect : OwnedEffect
        {
            private AudioPlaybackHandle handle;
            public override bool Begin(Feedback owner, FeedbackEntry entry, double now)
            {
                handle = default;
                if (AudioManager.Instance == null) { owner.Warn(entry, "Cần AudioManager trong scene."); return false; }
                handle = AudioManager.Instance.PlayFeedbackShot(entry.Clip, entry.Volume, entry.Pitch);
                if (!handle.IsPlayingOrLoading) owner.Warn(entry, "Không có nguồn SFX khả dụng hoặc clip chưa sẵn sàng.");
                return handle.IsPlayingOrLoading;
            }
            public override bool IsComplete(double now) => !handle.IsPlayingOrLoading;
            public override void Stop() => handle.Stop();
        }

        private sealed class TweenEffect : OwnedEffect
        {
            private TweenAnimator tween;
            private uint playbackVersion;
            public override bool Begin(Feedback owner, FeedbackEntry entry, double now)
            {
                playbackVersion = 0;
                tween = entry.Tween;
                if (tween == null || !tween.isActiveAndEnabled || tween.IsPlaying || !Acquire(tween))
                { owner.Warn(entry, "TweenAnimator đang bận hoặc bị tắt; bỏ qua entry."); return false; }
                tween.Play();
                playbackVersion = tween.PlaybackVersion;
                return tween.IsPlaying;
            }
            public override bool IsComplete(double now) => tween == null || tween.PlaybackVersion != playbackVersion || !tween.IsPlaying;
            public override void Stop()
            {
                try
                {
                    if (Owns && tween != null && tween.PlaybackVersion == playbackVersion && tween.IsPlaying) tween.Stop();
                }
                finally { ReleaseLease(); }
            }
        }

        private sealed class VfxEffect : OwnedEffect
        {
            private FeedbackEntry data;
            private FeedbackVfx vfx;
            private GameObject placed;
            private Transform anchor;
            private uint leaseVersion;
            private uint rentalVersion;
            private bool originalActive, activated, prepared;
            private double deadline;
            private Vector3 spawnPosition;
            private Quaternion spawnRotation;

            public override bool Begin(Feedback owner, FeedbackEntry entry, double now)
            {
                placed = null;
                vfx = null;
                anchor = null;
                activated = prepared = false;
                data = entry;
                deadline = now + (entry.VfxMode == FeedbackVfxMode.Placed && entry.PlacedMode == FeedbackPlacedMode.SetActive ||
                    entry.EndMode == FeedbackVfxEnd.Duration ? entry.Duration : entry.MaxLifetime);
                if (entry.VfxMode == FeedbackVfxMode.Placed && entry.PlacedMode == FeedbackPlacedMode.SetActive)
                {
                    placed = entry.PlacedObject;
                    if (!Acquire(placed)) { owner.Warn(entry, "Placed Object đang được Feedback khác sử dụng."); return false; }
                    originalActive = placed.activeSelf;
                    activated = true;
                    placed.SetActive(true);
                    return true;
                }
                switch (entry.VfxMode)
                {
                    case FeedbackVfxMode.Instantiate:
                        if (entry.Prefab.HasExternalSubEmitters)
                        { owner.Warn(entry, "Sub-emitter phải nằm trong hierarchy của FeedbackVfx."); return false; }
                        vfx = Object.Instantiate(entry.Prefab);
                        break;
                    case FeedbackVfxMode.Pool:
                        vfx = entry.Pool.Rent();
                        if (vfx != null) rentalVersion = vfx.RentalVersion;
                        break;
                    default:
                        vfx = entry.PlacedVfx;
                        if (vfx.IsAlive || !Acquire(vfx.gameObject))
                        { owner.Warn(entry, "Placed VFX đang phát hoặc đang được sử dụng; bỏ qua entry."); return false; }
                        originalActive = vfx.gameObject.activeSelf;
                        break;
                }
                if (vfx == null) { owner.Warn(entry, "Không lấy được VFX từ Pool."); return false; }
                leaseVersion = vfx.LeaseVersion;
                prepared = true;
                if (vfx.HasExternalSubEmitters)
                { owner.Warn(entry, "Sub-emitter phải nằm trong hierarchy của FeedbackVfx."); return false; }
                if (!vfx.HasParticles || (entry.EndMode == FeedbackVfxEnd.ParticlesFinished && vfx.HasLoopingParticles))
                { owner.Warn(entry, "VFX cần ParticleSystem không lặp; với hiệu ứng lặp hãy chọn Duration."); return false; }
                if (entry.VfxMode != FeedbackVfxMode.Placed)
                {
                    anchor = entry.Anchor != null ? entry.Anchor : owner.transform;
                    MoveToAnchor();
                    spawnPosition = vfx.transform.position;
                    spawnRotation = vfx.transform.rotation;
                }
                activated = true;
                vfx.gameObject.SetActive(true);
                // SetActive can call user code. Do not mistake a returned pool item for our current lease.
                if (vfx == null || (entry.VfxMode == FeedbackVfxMode.Pool && !entry.Pool.OwnsActive(vfx, rentalVersion))) return false;
                try { vfx.Play(owner.unscaled); }
                finally { if (vfx != null) leaseVersion = vfx.LeaseVersion; }
                return true;
            }

            private void MoveToAnchor()
            {
                if (anchor != null && vfx != null)
                    vfx.transform.SetPositionAndRotation(anchor.TransformPoint(data.PositionOffset), anchor.rotation * Quaternion.Euler(data.RotationOffset));
            }

            public override bool IsComplete(double now)
            {
                if (placed != null) return now >= deadline || !placed.activeInHierarchy;
                if (vfx == null) return true;
                // Playback restarts do not transfer ownership of an allocated instance or a pool rental.
                if (data.VfxMode == FeedbackVfxMode.Placed && vfx.LeaseVersion != leaseVersion) return true;
                if (data.VfxMode == FeedbackVfxMode.Pool && (data.Pool == null || !data.Pool.OwnsActive(vfx, rentalVersion))) return true;
                if (data.FollowAnchor && data.VfxMode != FeedbackVfxMode.Placed)
                {
                    if (anchor == null) return true;
                    MoveToAnchor();
                }
                else if (data.VfxMode != FeedbackVfxMode.Placed)
                    vfx.transform.SetPositionAndRotation(spawnPosition, spawnRotation);
                return !vfx.gameObject.activeInHierarchy || now >= deadline ||
                    (data.EndMode == FeedbackVfxEnd.ParticlesFinished && !vfx.IsAlive);
            }

            public override void Stop()
            {
                try
                {
                    if (placed != null)
                    {
                        if (Owns && activated) placed.SetActive(originalActive);
                        return;
                    }
                    if (!prepared || vfx == null) return;
                    switch (data.VfxMode)
                    {
                        case FeedbackVfxMode.Instantiate:
                            vfx.Stop();
                            vfx.gameObject.SetActive(false);
                            Object.Destroy(vfx.gameObject);
                            break;
                        case FeedbackVfxMode.Pool:
                            if (data.Pool != null) data.Pool.Return(vfx, rentalVersion);
                            break;
                        default:
                            if (Owns && vfx.LeaseVersion == leaseVersion)
                            {
                                vfx.Stop();
                                if (activated) vfx.gameObject.SetActive(originalActive);
                            }
                            break;
                    }
                }
                finally { ReleaseLease(); }
            }
        }
    }
}
