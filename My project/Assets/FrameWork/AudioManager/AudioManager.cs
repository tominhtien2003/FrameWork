using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace FrameWork
{

    [DefaultExecutionOrder(-1000)]
    public class AudioManager : MonoBehaviour
    {
    	private const string MusicVolumeParameter = "MusicVolume";
    	private const string SfxVolumeParameter = "SFXVolume";
    	private const float EnabledVolumeDb = 0f;
    	private const float MutedVolumeDb = -80f;

    	public static AudioManager Instance;

    	[Header("AUDIO MIXER")]
    	[SerializeField] private AudioMixer audioMixer;

    	[Header("MUSIC SOURCE")]
    	public AudioSource musicSource;

    	[Space]
    	[Header("SOUND SOURCE")]
    	public AudioSource[] soundSources;
    	public AudioSource[] loopSources;

    	private Queue<AudioSource> _queueSources, _queueLoops;
    	private Dictionary<AudioClip, AudioSource> _dicLoop = new ();
    	private AudioMixerGroup _musicMixerGroup;
    	private AudioMixerGroup _sfxMixerGroup;
        private readonly Dictionary<AudioSource, ulong> _playbackVersions = new Dictionary<AudioSource, ulong>();
        private ulong _nextPlaybackVersion;

    	[Header("GAME_AUDIO")]
    	[SerializeField] private AudioClip[] bgSound;
    	[SerializeField] private AudioClip buttonSound;
	
    	private void Awake()
    	{
    		Instance = this;

    		_queueSources = CreateSourceQueue(soundSources);
    		_queueLoops = CreateSourceQueue(loopSources);

    		CacheMixerGroups();
    		RouteSourcesToMixer();
    	}

    	private static Queue<AudioSource> CreateSourceQueue(AudioSource[] sources)
    	{
    		var queue = new Queue<AudioSource>(sources != null ? sources.Length : 0);
    		if (sources != null)
    			foreach (var source in sources)
    				if (source != null) queue.Enqueue(source);
    		return queue;
    	}

    	private static AudioSource TakeAvailableSource(Queue<AudioSource> queue)
    	{
            // Ưu tiên nguồn rảnh; chỉ lấy nguồn cũ nhất khi tất cả nguồn đang phát.
            int remaining = queue != null ? queue.Count : 0;
    		while (remaining-- > 0)
    		{
    			var source = queue.Dequeue();
                if (source == null) continue;
                if (!source.isPlaying) return source;
                queue.Enqueue(source);
    		}
    		return queue != null && queue.Count > 0 ? queue.Dequeue() : null;
    	}

    	private void Start()
    	{
    		UpdateMute();
    	}

    	public void UpdateMute()
    	{
    		bool isMusicMuted = !DataController.Setting_Music;
    		bool isSoundMuted = !DataController.Setting_SFX;

    		bool musicAppliedByMixer = SetMixerVolume(
    			MusicVolumeParameter,
    			isMusicMuted);
    		bool soundAppliedByMixer = SetMixerVolume(
    			SfxVolumeParameter,
    			isSoundMuted);

    		if (!musicAppliedByMixer)
    		{
    			ChangeMusic(isMusicMuted);
    		}

    		if (!soundAppliedByMixer)
    		{
    			ChangeSound(isSoundMuted);
    		}
    	}

    	private bool SetMixerVolume(string parameterName, bool isMuted)
    	{
    		return audioMixer != null && audioMixer.SetFloat(
    			parameterName,
    			isMuted ? MutedVolumeDb : EnabledVolumeDb);
    	}

    	private void CacheMixerGroups()
    	{
    		if (audioMixer == null)
    		{
    			return;
    		}

    		_musicMixerGroup = FindMixerGroup("Music");
    		_sfxMixerGroup = FindMixerGroup("SFX");
    	}

    	private AudioMixerGroup FindMixerGroup(string groupName)
    	{
    		AudioMixerGroup[] groups = audioMixer.FindMatchingGroups(groupName);
    		for (int i = 0; i < groups.Length; i++)
    		{
    			if (string.Equals(
    				groups[i].name,
    				groupName,
    				StringComparison.Ordinal))
    			{
    				return groups[i];
    			}
    		}

    		return groups.Length > 0 ? groups[0] : null;
    	}

    	private void RouteSourcesToMixer()
    	{
    		if (musicSource != null && _musicMixerGroup != null)
    		{
    			musicSource.outputAudioMixerGroup = _musicMixerGroup;
    		}

    		RouteSourcesToGroup(soundSources, _sfxMixerGroup);
    		RouteSourcesToGroup(loopSources, _sfxMixerGroup);
    	}

    	private static void RouteSourcesToGroup(
    		AudioSource[] sources,
    		AudioMixerGroup mixerGroup)
    	{
    		if (sources == null || mixerGroup == null)
    		{
    			return;
    		}

    		for (int i = 0; i < sources.Length; i++)
    		{
    			if (sources[i] != null)
    			{
    				sources[i].outputAudioMixerGroup = mixerGroup;
    			}
    		}
    	}

    	private void ChangeMusic(bool isMute)
    	{
            if (alternate != null) alternate.mute = isMute;
    		if (musicSource != null)
    		{
    			musicSource.mute = isMute;
    		}
    	}

    	void ChangeSound(bool isMute)
    	{
    		SetSourcesMuted(soundSources, isMute);
    		SetSourcesMuted(loopSources, isMute);
    	}

    	private static void SetSourcesMuted(AudioSource[] sources, bool muted)
    	{
    		if (sources == null) return;
    		foreach (var source in sources)
    			if (source != null) source.mute = muted;
    	}

        private Coroutine fading;
        private AudioSource alternate;

        public bool Crossfade(AudioClip clip, AudioSource spare, float seconds)
        {
            if (musicSource == null || spare == null || spare == musicSource || !isActiveAndEnabled ||
                clip == null || !(seconds > 0) || !Finite(seconds) || fading != null) return false;
            alternate = spare;
            fading = StartCoroutine(Fade(clip, seconds));
            return true;
        }

        private float musicGain;
        private System.Collections.IEnumerator Fade(AudioClip clip, float seconds)
        {
            musicGain = musicSource.volume;
            alternate.outputAudioMixerGroup = musicSource.outputAudioMixerGroup;
            alternate.loop = musicSource.loop;
            alternate.mute = musicSource.mute;
            alternate.clip = clip;
            alternate.volume = 0;
            alternate.Play();
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                if (musicSource == null || alternate == null) { CancelFade(); yield break; }
                alternate.volume = musicGain * t / seconds;
                musicSource.volume = musicGain - alternate.volume;
                yield return null;
            }
            if (musicSource == null || alternate == null) { CancelFade(); yield break; }
            musicSource.Stop();
            musicSource.volume = musicGain;
            musicSource = alternate;
            musicSource.volume = musicGain;
            alternate = null;
            fading = null;
        }

        private void OnDisable() => CancelFade();
        private void CancelFade()
        {
            if (fading == null) return;
            StopCoroutine(fading);
            if (alternate != null) alternate.Stop();
            if (musicSource != null) musicSource.volume = musicGain;
            alternate = null;
            fading = null;
        }

        // Unity gives smaller numeric priorities precedence.
        public bool PlayPriority(AudioClip clip, int priority, float volume = 1f)
        {
            if (clip == null || !Finite(volume) || _queueSources == null) return false;
            priority = Mathf.Clamp(priority, 0, 256);
            AudioSource chosen = null;
            foreach (var candidate in _queueSources)
            {
                if (candidate == null || !candidate.isActiveAndEnabled) continue;
                if (!candidate.isPlaying) { chosen = candidate; break; }
                if (candidate.priority >= priority && (chosen == null || candidate.priority > chosen.priority)) chosen = candidate;
            }
            if (chosen == null) return false;
            InvalidatePlayback(chosen);
            chosen.Stop();
            chosen.priority = priority;
            chosen.pitch = 1f;
            chosen.volume = Mathf.Clamp01(volume);
            chosen.clip = clip;
            chosen.loop = false;
            chosen.Play();
            return true;
        }

        public void PlayBgSound(int index)
    	{
    		if(musicSource == null || bgSound == null || index < 0 || index >= bgSound.Length) return;
            CancelFade();
            InvalidatePlayback(musicSource);
    		musicSource.clip = bgSound[index];
    		musicSource.Play();
    	}

    	public virtual void PlayShot(AudioClip clip, float volume = 1f)
    	{
    		if (clip == null)
    		{
    			return;
    		}
    		var source = TakeAvailableSource(_queueSources);
    		if (source == null) return;
            InvalidatePlayback(source);
            // Mỗi nguồn chỉ phát một âm để đổi pitch không ảnh hưởng âm đang phát trước đó.
            source.Stop();
            source.pitch = 1f;
    		source.volume = volume;
    		source.PlayOneShot(clip);
    		_queueSources.Enqueue(source);
    	}

        /// <summary>Phát hiệu ứng với pitch ngẫu nhiên. Không thay đổi nhạc nền hoặc âm lặp.</summary>
        public bool PlayShotRandomized(AudioClip clip, float minPitch = 0.9f,
            float maxPitch = 1.1f, float volume = 1f)
        {
            if (clip == null || float.IsNaN(minPitch) || float.IsInfinity(minPitch) ||
                float.IsNaN(maxPitch) || float.IsInfinity(maxPitch)) return false;
            var source = TakeAvailableSource(_queueSources);
            if (source == null) return false;
            InvalidatePlayback(source);
            float lower = Mathf.Clamp(Mathf.Min(minPitch, maxPitch), 0.01f, 3f);
            float upper = Mathf.Clamp(Mathf.Max(minPitch, maxPitch), lower, 3f);
            // Khi hết nguồn rảnh, nguồn cũ nhất được dừng trước khi dùng lại.
            source.Stop();
            source.pitch = UnityEngine.Random.Range(lower, upper);
            source.volume = Mathf.Clamp01(volume);
            source.PlayOneShot(clip);
            _queueSources.Enqueue(source);
            return true;
        }

        /// <summary>Chọn ngẫu nhiên một clip hợp lệ, rồi phát với pitch ngẫu nhiên.</summary>
        public bool PlayRandomShot(AudioClip[] clips, float minPitch = 0.9f,
            float maxPitch = 1.1f, float volume = 1f)
        {
            if (clips == null || clips.Length == 0) return false;
            int count = 0;
            foreach (var clip in clips) if (clip != null) count++;
            if (count == 0) return false;
            int selected = UnityEngine.Random.Range(0, count);
            foreach (var clip in clips)
            {
                if (clip == null) continue;
                if (selected-- == 0) return PlayShotRandomized(clip, minPitch, maxPitch, volume);
            }
            return false;
        }

        /// <summary>
        /// Phát một âm có handle riêng. Stop trên handle cũ không dừng âm mới khi nguồn được tái sử dụng.
        /// Nguồn âm dùng cùng hàng đợi, AudioMixer và cài đặt SFX với PlayShot.
        /// </summary>
        public AudioPlaybackHandle PlayFeedbackShot(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null || !Finite(volume) || !Finite(pitch)) return default;
            var source = TakeAvailableSource(_queueSources);
            if (source == null) return default;
            ulong version = InvalidatePlayback(source);
            source.Stop();
            source.loop = false;
            source.clip = clip;
            source.volume = Mathf.Clamp01(volume);
            source.pitch = Mathf.Clamp(pitch, 0.01f, 3f);
            source.Play();
            _queueSources.Enqueue(source);
            return new AudioPlaybackHandle(this, source, clip, version);
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private ulong InvalidatePlayback(AudioSource source)
        {
            _nextPlaybackVersion = unchecked(_nextPlaybackVersion + 1);
            if (_nextPlaybackVersion == 0) ++_nextPlaybackVersion;
            _playbackVersions[source] = _nextPlaybackVersion;
            return _nextPlaybackVersion;
        }

        private static bool KeepsFeedbackAlive(bool playing, AudioDataLoadState state) =>
            playing || state == AudioDataLoadState.Loading;

        internal bool IsFeedbackPlaybackPlaying(AudioSource source, AudioClip clip, ulong version, bool includeLoading = false)
        {
            return source != null && source.clip == clip && clip != null &&
                (includeLoading ? KeepsFeedbackAlive(source.isPlaying, clip.loadState) : source.isPlaying) &&
                _playbackVersions.TryGetValue(source, out ulong current) && current == version;
        }

        internal void StopFeedbackPlayback(AudioSource source, AudioClip clip, ulong version)
        {
            // A paused source or an asynchronously loading clip must still be cancellable by its owner.
            if (source == null || source.clip != clip || !_playbackVersions.TryGetValue(source, out ulong current) || current != version) return;
            InvalidatePlayback(source);
            source.Stop();
        }

    	public void PlayLoop(AudioClip clip, float volume = 1f)
    	{
            if (clip == null || _dicLoop == null) return;
            if (_dicLoop.TryGetValue(clip, out var existing))
            {
                if (existing != null) return;
                _dicLoop.Remove(clip);
                if (!ReferenceEquals(existing, null)) _playbackVersions.Remove(existing);
            }

            var loopSource = TakeAvailableSource(_queueLoops);
    		if (loopSource == null) return;
            InvalidatePlayback(loopSource);
            loopSource.loop = true;
    		loopSource.volume = volume;
    		loopSource.clip = clip;
    		loopSource.Play();
    		_dicLoop.Add(clip, loopSource);
    	}

    	public void StopLoop(AudioClip clip)
    	{
    		if (!clip || _dicLoop == null || !_dicLoop.ContainsKey(clip))
    		{
    			return;
    		}
    		var loopSource = _dicLoop[clip];
    		_dicLoop.Remove(clip);
    		if (loopSource)
    		{
                InvalidatePlayback(loopSource);
    			loopSource.Stop();
    			_queueLoops.Enqueue(loopSource);
    		}
    	}
	
    	public void PlayButtonSound()
    	{
    		PlayShot(buttonSound);
    	}
    }

}
