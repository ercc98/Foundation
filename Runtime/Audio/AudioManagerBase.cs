using UnityEngine;
using UnityEngine.Audio;
using System;
using System.Collections;
using System.Collections.Generic;

namespace ErccDev.Foundation.Audio
{
    /// <summary>
    /// Base audio manager. One per project: a duplicate destroys its whole GameObject, so keep it on its own
    /// GameObject, and subclasses overriding Awake/Start/OnDisable/OnDestroy must call base.
    /// Volumes go to the mixer when one is assigned; without it they scale the sources directly.
    /// </summary>
    public abstract class AudioManagerBase : MonoBehaviour, IAudioService, IAudioFadeService
    {
        [Header("Sound Groups (ScriptableObjects)")]
        public SoundGroup ambientGroup;
        public SoundGroup musicGroup;
        public SoundGroup sfxGroup;
        public SoundGroup uiGroup;
        public SoundGroup voiceGroup;

        [Header("Main Audio Sources (one per category)")]
        public AudioSource ambientSource;
        public AudioSource musicSource;
        public AudioSource sfxSource;
        public AudioSource uiSource;
        public AudioSource voiceSource;

        [Header("SFX Voice Pool (optional overlap)")]
        [SerializeField] private bool useSfxPool = true;
        [SerializeField, Min(1)] private int sfxVoices = 8;
        private readonly List<AudioSource> _sfxPool = new();
        private int _sfxIndex;

        [Header("Audio Mixer (optional)")]
        [Tooltip("Expose params named: AmbientVolume, MusicVolume, SFXVolume, UIVolume, VoiceVolume. Empty: volumes scale the sources.")]
        public AudioMixer audioMixer;

        // Track current loop per category for precise StopLoop(id)
        private readonly Dictionary<SoundCategory, AudioClip> _currentLoop = new();
        private readonly Dictionary<SoundCategory, SoundEntry> _loopEntry  = new();
        private readonly Dictionary<SoundCategory, float>      _loopVolume = new();   // entry volume, before the category volume
        private readonly Dictionary<SoundCategory, float>      _loopLevel  = new();   // fade-in progress, 0..1
        private readonly Dictionary<SoundEntry, float>         _lastPlayed = new();   // unscaled time, for minInterval

        // Fades: the outgoing loop moves to one fade voice per category, so the main source is free for the next loop.
        private readonly Dictionary<SoundCategory, AudioSource> _fadeVoice = new();
        private readonly Dictionary<SoundCategory, Coroutine>   _fadeIn    = new();
        private readonly Dictionary<SoundCategory, Coroutine>   _fadeOut   = new();

        private static AudioManagerBase _instance;
        private IAudioSettingsStore _settings;

        /// <summary>Where volumes/toggles persist (PlayerPrefs unless replaced via <see cref="SetSettingsStore"/>).</summary>
        public IAudioSettingsStore SettingsStore => _settings ??= new PlayerPrefsAudioSettingsStore();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;

        // ---------------- Lifecycle ----------------

        protected virtual void Awake()
        {
            // One manager per project: a duplicate (e.g. reloading the boot scene) destroys itself.
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            ambientGroup?.Init();
            musicGroup?.Init();
            sfxGroup?.Init();
            uiGroup?.Init();
            voiceGroup?.Init();

            if (useSfxPool && sfxSource != null && _sfxPool.Count == 0)
                BuildSfxPool();

            // Restore toggles/volumes
            LoadPersistedSettings();
        }

        /// <summary>Re-applies the saved volumes: the mixer ignores SetFloat during Awake. Overrides must call <c>base.Start()</c>.</summary>
        protected virtual void Start()
        {
            if (_instance == this) LoadPersistedSettings();
        }

        /// <summary>Finishes running fades at once (coroutines stop on disable). Overrides must call <c>base.OnDisable()</c>.</summary>
        protected virtual void OnDisable()
        {
            foreach (SoundCategory cat in Enum.GetValues(typeof(SoundCategory)))
                CompleteFades(cat);
        }

        /// <summary>Releases the singleton slot. Overrides must call <c>base.OnDestroy()</c>.</summary>
        protected virtual void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        /// <summary>Flushes a buffering settings store when the app goes to the background. Overrides must call base.</summary>
        protected virtual void OnApplicationPause(bool paused)
        {
            if (paused) FlushSettings();
        }

        /// <summary>Flushes a buffering settings store on quit. Overrides must call base.</summary>
        protected virtual void OnApplicationQuit() => FlushSettings();

        // ---------------- IAudioService ----------------

        public void Play(string id, SoundCategory category)
        {
            var entry  = GetGroup(category)?.Get(id);
            var source = GetSource(category);
            var clip   = entry?.PickClip();
            if (clip == null || source == null)
            {
                Debug.LogWarning($"[Audio] '{id}' not found in {category}.");
                return;
            }
            if (!PassesInterval(entry)) return;

            float gain = CategoryGain(category);

            if (category == SoundCategory.SFX && useSfxPool && _sfxPool.Count > 0)
            {
                var voice = NextSfxVoice();
                ApplyJitter(voice, entry, gain);
                voice.PlayOneShot(clip, 1f);    // volume already set by ApplyJitter
            }
            else if (LoopRunning(category, source))
            {
                // A loop runs on this source: keep its volume and pitch, scale the one-shot against it (no pitch jitter).
                float v = JitteredVolume(entry) * gain;
                source.PlayOneShot(clip, Mathf.Clamp01(v / Mathf.Max(source.volume, 0.0001f)));
            }
            else
            {
                ApplyJitter(source, entry, gain);
                source.PlayOneShot(clip, 1f);   // volume already set by ApplyJitter
            }
        }

        public void Play(Enum id, SoundCategory category) => Play(id.ToString(), category);

        public void PlayLoop(string id, SoundCategory category)
        {
            var entry  = GetGroup(category)?.Get(id);
            var source = GetSource(category);
            var clip   = entry?.PickClip();
            if (clip == null || source == null)
            {
                Debug.LogWarning($"[Audio] Loop '{id}' not found in {category}.");
                return;
            }

            CancelFades(category);
            StartLoop(category, source, entry, clip, 1f);
        }

        public void PlayLoop(Enum id, SoundCategory category) => PlayLoop(id.ToString(), category);

        public virtual void StopLoop(SoundCategory category)
        {
            CancelFades(category);
            var src = GetSource(category);
            if (src != null && src.isPlaying && src.loop) src.Stop();
            ForgetLoop(category);
        }

        /// <summary>Stops the category's loop only if it is the one started with <paramref name="id"/>.</summary>
        public void StopLoop(string id, SoundCategory category)
        {
            var src   = GetSource(category);
            var entry = GetGroup(category)?.Get(id);
            if (src == null || entry == null) return;
            if (!_loopEntry.TryGetValue(category, out var current) || current != entry) return;

            CancelFades(category);
            src.Stop();
            ForgetLoop(category);
        }

        public void StopLoop(Enum id, SoundCategory category) => StopLoop(id.ToString(), category);

        public void SetVolume(SoundCategory category, float volume01)
        {
            SettingsStore.SetVolume(category, Mathf.Clamp01(volume01));
            // A muted category stays silent: the new volume applies when it is turned back on.
            ApplyVolume(category, SettingsStore.GetEnabled(category) ? volume01 : 0f);
        }

        /// <summary>
        /// Plugs a custom settings store (null restores PlayerPrefs) and re-applies its values to the mixer.
        /// Call it before Awake (e.g. from a subclass) or at any time after.
        /// </summary>
        public void SetSettingsStore(IAudioSettingsStore store)
        {
            _settings = store ?? new PlayerPrefsAudioSettingsStore();
            LoadPersistedSettings();
        }

        /// <summary>Pushes a volume to the mixer (or, without one, to the running loop) without touching the persisted preference.</summary>
        protected void ApplyVolume(SoundCategory category, float volume01)
        {
            volume01 = Mathf.Clamp01(volume01);
            if (audioMixer != null)
            {
                float dB = Mathf.Log10(Mathf.Clamp(volume01, 0.0001f, 1f)) * 20f;
                audioMixer.SetFloat($"{category}Volume", dB);
                return;
            }

            // No mixer: scale the running loop now; one-shots pick the volume up when they play.
            var src = GetSource(category);
            if (src != null && !_fadeIn.ContainsKey(category) && _loopVolume.TryGetValue(category, out var entryVol))
                src.volume = entryVol * volume01;
        }

        public void Toggle(SoundCategory category, bool isOn)
        {
            SettingsStore.SetEnabled(category, isOn);

            // Apply: stored vol or 0 (muting must not overwrite the stored vol)
            float vol = isOn ? SettingsStore.GetVolume(category) : 0f;
            ApplyVolume(category, vol);
        }

        // ---------------- IAudioFadeService ----------------

        public void PlayLoop(string id, SoundCategory category, float fadeSeconds)
        {
            if (fadeSeconds <= 0f || !isActiveAndEnabled) { PlayLoop(id, category); return; }

            var entry  = GetGroup(category)?.Get(id);
            var source = GetSource(category);
            var clip   = entry?.PickClip();
            if (clip == null || source == null)
            {
                Debug.LogWarning($"[Audio] Loop '{id}' not found in {category}.");
                return;
            }

            CancelFades(category);
            if (LoopRunning(category, source)) FadeOutOnVoice(category, source, fadeSeconds);

            StartLoop(category, source, entry, clip, 0f);
            _fadeIn[category] = StartCoroutine(FadeIn(category, source, fadeSeconds));
        }

        public void PlayLoop(Enum id, SoundCategory category, float fadeSeconds) => PlayLoop(id.ToString(), category, fadeSeconds);

        public void StopLoop(SoundCategory category, float fadeSeconds)
        {
            if (fadeSeconds <= 0f || !isActiveAndEnabled) { StopLoop(category); return; }

            var src = GetSource(category);
            if (!LoopRunning(category, src))
            {
                if (!_fadeOut.ContainsKey(category)) StopLoop(category);   // already fading out: let it finish
                return;
            }

            CancelFades(category);
            FadeOutOnVoice(category, src, fadeSeconds);
            ForgetLoop(category);
        }

        // ---------------- Helpers ----------------

        protected AudioSource GetSource(SoundCategory c) => c switch
        {
            SoundCategory.Ambient => ambientSource,
            SoundCategory.Music   => musicSource,
            SoundCategory.SFX     => sfxSource,
            SoundCategory.UI      => uiSource,
            SoundCategory.Voice   => voiceSource,
            _ => null
        };

        protected SoundGroup GetGroup(SoundCategory c) => c switch
        {
            SoundCategory.Ambient => ambientGroup,
            SoundCategory.Music   => musicGroup,
            SoundCategory.SFX     => sfxGroup,
            SoundCategory.UI      => uiGroup,
            SoundCategory.Voice   => voiceGroup,
            _ => null
        };

        /// <summary>Volume multiplier for the sources: 1 with a mixer (it holds the volumes), else the saved volume, 0 when muted.</summary>
        protected float CategoryGain(SoundCategory c)
            => audioMixer != null ? 1f : (SettingsStore.GetEnabled(c) ? SettingsStore.GetVolume(c) : 0f);

        void StartLoop(SoundCategory category, AudioSource source, SoundEntry entry, AudioClip clip, float level)
        {
            _currentLoop[category] = clip;
            _loopEntry[category]   = entry;
            _loopVolume[category]  = Mathf.Clamp01(entry.volume);
            _loopLevel[category]   = level;

            source.Stop();
            source.clip   = clip;
            source.volume = LoopTarget(category) * level;
            source.pitch  = 1f;     // a one-shot's pitch jitter must not carry into the loop
            source.loop   = true;
            source.Play();
        }

        // source.loop alone is not enough: it stays set after StopLoop, while one-shots keep the source playing.
        bool LoopRunning(SoundCategory category, AudioSource source)
            => source != null && source.isPlaying && _currentLoop.ContainsKey(category);

        void ForgetLoop(SoundCategory category)
        {
            _currentLoop.Remove(category);
            _loopEntry.Remove(category);
            _loopVolume.Remove(category);
            _loopLevel.Remove(category);
        }

        bool PassesInterval(SoundEntry entry)
        {
            if (entry.minInterval <= 0f) return true;
            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(entry, out var last) && now - last < entry.minInterval) return false;
            _lastPlayed[entry] = now;
            return true;
        }

        void BuildSfxPool()
        {
            Transform parent = sfxSource.transform.parent ?? transform;
            for (int i = 0; i < sfxVoices; i++)
            {
                var v = CloneSource(sfxSource, parent, $"SFXVoice_{i}");
                v.loop = false;
                _sfxPool.Add(v);
            }
        }

        AudioSource NextSfxVoice()
        {
            _sfxIndex = (_sfxIndex + 1) % _sfxPool.Count;
            return _sfxPool[_sfxIndex];
        }

        // Instantiate keeps everything on the source's GameObject (filters included), but cloning a GameObject that
        // holds the manager or other sources would duplicate them: those get a fresh source with the same settings.
        static AudioSource CloneSource(AudioSource src, Transform parent, string name)
        {
            bool alone = src.GetComponent<AudioManagerBase>() == null && src.GetComponents<AudioSource>().Length == 1;
            AudioSource v;
            if (alone)
            {
                v = Instantiate(src, parent);
            }
            else
            {
                v = new GameObject().AddComponent<AudioSource>();
                v.transform.SetParent(parent, false);
                CopySettings(src, v);
            }
            v.name        = name;
            v.playOnAwake = false;
            return v;
        }

        static void CopySettings(AudioSource from, AudioSource to)
        {
            to.outputAudioMixerGroup = from.outputAudioMixerGroup;
            to.volume                = from.volume;
            to.pitch                 = from.pitch;
            to.priority              = from.priority;
            to.panStereo             = from.panStereo;
            to.spatialBlend          = from.spatialBlend;
            to.reverbZoneMix         = from.reverbZoneMix;
            to.dopplerLevel          = from.dopplerLevel;
            to.spread                = from.spread;
            to.rolloffMode           = from.rolloffMode;
            to.minDistance           = from.minDistance;
            to.maxDistance           = from.maxDistance;
            to.bypassEffects         = from.bypassEffects;
            to.bypassListenerEffects = from.bypassListenerEffects;
            to.bypassReverbZones     = from.bypassReverbZones;
            to.ignoreListenerPause   = from.ignoreListenerPause;
            to.ignoreListenerVolume  = from.ignoreListenerVolume;
            to.mute                  = from.mute;
        }

        static float JitteredVolume(SoundEntry e)
            => Mathf.Clamp01(e.volume + UnityEngine.Random.Range(-e.volumeJitter, e.volumeJitter));

        static void ApplyJitter(AudioSource src, SoundEntry e, float gain = 1f)
        {
            if (!src || e == null) return;
            float p = 1f + UnityEngine.Random.Range(-e.pitchJitter, e.pitchJitter);
            src.volume = JitteredVolume(e) * gain;
            src.pitch  = Mathf.Clamp(p, 0.5f, 2f);
        }

        void LoadPersistedSettings()
        {
            foreach (SoundCategory cat in Enum.GetValues(typeof(SoundCategory)))
            {
                float vol = SettingsStore.GetVolume(cat);
                bool  on  = SettingsStore.GetEnabled(cat);
                ApplyVolume(cat, on ? vol : 0f);
            }
        }

        void FlushSettings() => (SettingsStore as IFlushableAudioSettingsStore)?.Flush();

        // ---------------- Fades ----------------

        // Moves the running loop to the category's fade voice (same clip, same position) and fades it out there.
        void FadeOutOnVoice(SoundCategory category, AudioSource main, float seconds)
        {
            var   voice = FadeVoice(category, main);
            int   pos   = main.timeSamples;
            float from  = _loopVolume[category] * _loopLevel[category];   // without the category volume: it can change mid-fade

            voice.Stop();
            voice.clip   = main.clip;
            voice.loop   = true;
            voice.pitch  = main.pitch;
            voice.volume = main.volume;
            voice.Play();
            voice.timeSamples = pos;
            main.Stop();

            _fadeOut[category] = StartCoroutine(FadeOut(category, voice, from, seconds));
        }

        AudioSource FadeVoice(SoundCategory category, AudioSource main)
        {
            if (_fadeVoice.TryGetValue(category, out var v) && v != null) return v;
            v = CloneSource(main, main.transform.parent ?? transform, $"{category}FadeVoice");
            _fadeVoice[category] = v;
            return v;
        }

        float LoopTarget(SoundCategory c) => (_loopVolume.TryGetValue(c, out var v) ? v : 1f) * CategoryGain(c);

        IEnumerator FadeIn(SoundCategory category, AudioSource src, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                _loopLevel[category] = t / seconds;
                src.volume = LoopTarget(category) * _loopLevel[category];
                yield return null;
            }
            _loopLevel[category] = 1f;
            src.volume = LoopTarget(category);
            _fadeIn.Remove(category);
        }

        IEnumerator FadeOut(SoundCategory category, AudioSource voice, float from, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                voice.volume = from * CategoryGain(category) * (1f - t / seconds);
                yield return null;
            }
            voice.Stop();
            _fadeOut.Remove(category);
        }

        // Instant calls cut every fade of the category: the fading-out voice stops, a fading-in loop is replaced or stopped.
        void CancelFades(SoundCategory category)
        {
            if (_fadeIn.Remove(category, out var fin) && fin != null) StopCoroutine(fin);
            if (_fadeOut.Remove(category, out var fout) && fout != null) StopCoroutine(fout);
            if (_fadeVoice.TryGetValue(category, out var voice) && voice != null) voice.Stop();
        }

        // On disable: a fading-in loop jumps to its volume, a fading-out one stops.
        void CompleteFades(SoundCategory category)
        {
            bool fadingIn = _fadeIn.ContainsKey(category);
            CancelFades(category);
            var src = GetSource(category);
            if (!fadingIn || src == null) return;
            _loopLevel[category] = 1f;
            src.volume = LoopTarget(category);
        }
    }
}
