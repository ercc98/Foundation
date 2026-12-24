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
    public abstract class AudioManagerBase : MonoBehaviour, IAudioService, IAudioFadeService, IAudioMasterService, IAudioControlService, IAudioPositionService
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

        // Controlled sounds: one source each, taken from (and returned to) a list of free ones per category.
        // Positioned ones keep their own list, their sources are set up as 3D.
        private readonly List<AudioHandle> _handles = new();
        private readonly Dictionary<(SoundCategory, bool positioned), Stack<AudioSource>> _freeVoices = new();
        private readonly HashSet<SoundCategory> _pausedCategories = new();
        private Coroutine _runner;
        private bool _stoppingHandles;

        private AudioRecovery _recovery;
        private AudioRecovery Recovery => _recovery ??= new AudioRecovery(_pausedCategories, _handles);

        // Master when the settings store cannot hold it (see IMasterAudioSettingsStore)
        private float _masterVolume  = 1f;
        private bool  _masterEnabled = true;

        private static AudioManagerBase _instance;
        private IAudioSettingsStore _settings;

        /// <summary>The running manager, whatever its class.</summary>
        internal static AudioManagerBase Current => _instance;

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

            ambientGroup?.Rebuild();
            musicGroup?.Rebuild();
            sfxGroup?.Rebuild();
            uiGroup?.Rebuild();
            voiceGroup?.Rebuild();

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

        /// <summary>Starts listening for audio device changes. Overrides must call <c>base.OnEnable()</c>.</summary>
        protected virtual void OnEnable()
        {
            if (_instance != this) return;
            AudioSettings.OnAudioConfigurationChanged -= HandleConfigurationChanged;   // a subclass may hide OnDisable
            AudioSettings.OnAudioConfigurationChanged += HandleConfigurationChanged;
            if (Recovery.HasLoops) StartRunner();   // a loop may have started while disabled
        }

        /// <summary>Finishes running fades and stops controlled sounds (nothing updates them while disabled). Overrides must call <c>base.OnDisable()</c>.</summary>
        protected virtual void OnDisable()
        {
            AudioSettings.OnAudioConfigurationChanged -= HandleConfigurationChanged;
            foreach (SoundCategory cat in Enum.GetValues(typeof(SoundCategory)))
                CompleteFades(cat);
            StopHandles();
            Recovery.CancelChecks();
        }

        /// <summary>Releases the singleton slot. Overrides must call <c>base.OnDestroy()</c>.</summary>
        protected virtual void OnDestroy()
        {
            AudioSettings.OnAudioConfigurationChanged -= HandleConfigurationChanged;
            if (_instance == this) _instance = null;
        }

        /// <summary>Flushes a buffering settings store when the app goes to the background, and recovers lost sounds when it is back. Overrides must call base.</summary>
        protected virtual void OnApplicationPause(bool paused)
        {
            if (paused) FlushSettings();
            if (!isActiveAndEnabled) return;
            if (paused) Recovery.OnSuspended();
            else        Recovery.OnResumed();
        }

        /// <summary>Flushes a buffering settings store on quit. Overrides must call base.</summary>
        protected virtual void OnApplicationQuit() => FlushSettings();

        // ---------------- IAudioService ----------------

        public void Play(string id, SoundCategory category)
        {
            if (!TryResolve(id, category, "", out var entry, out var source)) return;
            if (IsCategoryPaused(category) || !PassesInterval(entry)) return;

            var   clip = entry.PickClip();   // after the interval: a skipped play must not use up a variation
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
            if (!TryResolve(id, category, "Loop ", out var entry, out var source)) return;

            CancelFades(category);
            StartLoop(category, source, entry, entry.PickClip(), 1f);
        }

        public void PlayLoop(Enum id, SoundCategory category) => PlayLoop(id.ToString(), category);

        public virtual void StopLoop(SoundCategory category)
        {
            CancelFades(category);
            var src = GetSource(category);
            // isPlaying is false while the category or the listener is paused.
            if (src != null && src.loop && (src.isPlaying || _currentLoop.ContainsKey(category) || IsCategoryPaused(category))) src.Stop();
            ForgetLoop(category);
        }

        /// <summary>Stops the category's loop only if it is the one started with <paramref name="id"/>.</summary>
        public void StopLoop(string id, SoundCategory category)
        {
            var src   = GetSource(category);
            var entry = GetGroup(category)?.Get(id);
            if (src == null || entry == null) return;
            if (!_loopEntry.TryGetValue(category, out var current) || current.id != entry.id) return;   // by id: an edit in the inspector replaces the entries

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

        /// <summary>Pushes a volume, scaled by the master, to the mixer (or, without one, to the running loop) without touching the persisted preference.</summary>
        protected void ApplyVolume(SoundCategory category, float volume01)
        {
            volume01 = Mathf.Clamp01(volume01) * MasterGain;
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

            if (!TryResolve(id, category, "Loop ", out var entry, out var source)) return;

            CancelFades(category);
            if (LoopRunning(category, source)) FadeOutOnVoice(category, source, fadeSeconds);

            StartLoop(category, source, entry, entry.PickClip(), 0f);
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

        // ---------------- IAudioMasterService ----------------

        public float MasterVolume  => SettingsStore is IMasterAudioSettingsStore m ? m.GetMasterVolume()  : _masterVolume;
        public bool  MasterEnabled => SettingsStore is IMasterAudioSettingsStore m ? m.GetMasterEnabled() : _masterEnabled;

        public void SetMasterVolume(float volume01)
        {
            _masterVolume = Mathf.Clamp01(volume01);
            (SettingsStore as IMasterAudioSettingsStore)?.SetMasterVolume(_masterVolume);
            LoadPersistedSettings();   // every category depends on the master
        }

        public void ToggleMaster(bool isOn)
        {
            _masterEnabled = isOn;
            (SettingsStore as IMasterAudioSettingsStore)?.SetMasterEnabled(isOn);
            LoadPersistedSettings();
        }

        // ---------------- IAudioControlService ----------------

        public IAudioHandle PlayControlled(string id, SoundCategory category, bool loop = false) => StartHandle(id, category, loop);

        public IAudioHandle PlayControlled(Enum id, SoundCategory category, bool loop = false) => PlayControlled(id.ToString(), category, loop);

        public void PauseCategory(SoundCategory category)
        {
            if (!_pausedCategories.Add(category)) return;
            foreach (var src in SharedSources(category)) src.Pause();
            foreach (var h in _handles) if (h.Category == category) h.SetCategoryPaused(true);
        }

        public void ResumeCategory(SoundCategory category)
        {
            if (!_pausedCategories.Remove(category)) return;
            foreach (var src in SharedSources(category)) src.UnPause();
            foreach (var h in _handles) if (h.Category == category) h.SetCategoryPaused(false);
        }

        public bool IsCategoryPaused(SoundCategory category) => _pausedCategories.Contains(category);

        // ---------------- IAudioPositionService ----------------

        public IAudioHandle PlayAt(string id, SoundCategory category, Vector3 position, bool loop = false)
            => StartHandle(id, category, loop, position);

        public IAudioHandle PlayAt(Enum id, SoundCategory category, Vector3 position, bool loop = false) => PlayAt(id.ToString(), category, position, loop);

        public IAudioHandle PlayAttached(string id, SoundCategory category, Transform target, bool loop = false)
        {
            if (AudioHandle.IsAlive(target)) return StartHandle(id, category, loop, target.position, target);

            Debug.LogWarning($"[Audio] '{id}' not played in {category}: its target is missing or inactive.");
            return AudioHandle.NotPlayed();
        }

        public IAudioHandle PlayAttached(Enum id, SoundCategory category, Transform target, bool loop = false) => PlayAttached(id.ToString(), category, target, loop);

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

        /// <summary>Volume multiplier for the sources: 1 with a mixer (it holds the volumes), else category and master volume, 0 when muted.</summary>
        protected float CategoryGain(SoundCategory c)
            => audioMixer != null ? 1f : (SettingsStore.GetEnabled(c) ? SettingsStore.GetVolume(c) * MasterGain : 0f);

        float MasterGain => MasterEnabled ? MasterVolume : 0f;

        bool TryResolve(string id, SoundCategory category, string kind, out SoundEntry entry, out AudioSource source)
        {
            entry  = GetGroup(category)?.Get(id);
            source = GetSource(category);
            if (entry != null && entry.HasClip && source != null) return true;

            Debug.LogWarning($"[Audio] {kind}'{id}' not found in {category}.");
            return false;
        }

        void StartLoop(SoundCategory category, AudioSource source, SoundEntry entry, AudioClip clip, float level)
        {
            _currentLoop[category] = clip;
            _loopEntry[category]   = entry;
            _loopVolume[category]  = Mathf.Clamp01(entry.volume);
            _loopLevel[category]   = level;
            Recovery.AddLoop(category, source);
            StartRunner();

            source.Stop();
            source.clip   = clip;
            source.volume = LoopTarget(category) * level;
            source.pitch  = 1f;     // a one-shot's pitch jitter must not carry into the loop
            source.loop   = true;
            source.Play();
            if (IsCategoryPaused(category)) source.Pause();
        }

        // source.loop alone is not enough: it stays set after StopLoop, while one-shots keep the source playing.
        bool LoopRunning(SoundCategory category, AudioSource source)
            => source != null && _currentLoop.ContainsKey(category) && (source.isPlaying || IsCategoryPaused(category));

        void ForgetLoop(SoundCategory category)
        {
            _currentLoop.Remove(category);
            _loopEntry.Remove(category);
            _loopVolume.Remove(category);
            _loopLevel.Remove(category);
            Recovery.RemoveLoop(category);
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
                var v = AudioSourceCloner.Clone(sfxSource, parent, $"SFXVoice_{i}");
                v.loop = false;
                _sfxPool.Add(v);
            }
        }

        AudioSource NextSfxVoice()
        {
            _sfxIndex = (_sfxIndex + 1) % _sfxPool.Count;
            return _sfxPool[_sfxIndex];
        }

        static float JitteredVolume(SoundEntry e)
            => Mathf.Clamp01(e.volume + UnityEngine.Random.Range(-e.volumeJitter, e.volumeJitter));

        static float JitteredPitch(SoundEntry e)
            => Mathf.Clamp(1f + UnityEngine.Random.Range(-e.pitchJitter, e.pitchJitter), 0.5f, 2f);

        static void ApplyJitter(AudioSource src, SoundEntry e, float gain = 1f)
        {
            if (!src || e == null) return;
            src.volume = JitteredVolume(e) * gain;
            src.pitch  = JitteredPitch(e);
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

        // ---------------- Controlled sounds ----------------

        // The sources that hold loops, fades and one-shots; controlled sounds pause through their handle.
        IEnumerable<AudioSource> SharedSources(SoundCategory category)
        {
            var main = GetSource(category);
            if (main != null) yield return main;
            if (_fadeVoice.TryGetValue(category, out var fade) && fade != null) yield return fade;
            if (category != SoundCategory.SFX) yield break;
            foreach (var v in _sfxPool) if (v != null) yield return v;
        }

        IAudioHandle StartHandle(string id, SoundCategory category, bool loop, Vector3? position = null, Transform target = null)
        {
            if (!TryResolve(id, category, "", out var entry, out var source)) return AudioHandle.NotPlayed();
            if (_stoppingHandles || !isActiveAndEnabled || !PassesInterval(entry)) return AudioHandle.NotPlayed();

            var voice = TakeVoice(category, source, position.HasValue);
            voice.clip = entry.PickClip();
            voice.loop = loop;
            if (position.HasValue) PlaceVoice(voice, source, entry, position.Value);

            var handle = new AudioHandle(voice, category, JitteredVolume(entry), JitteredPitch(entry),
                                         () => CategoryGain(category), IsCategoryPaused(category), position, target);
            _handles.Add(handle);
            StartRunner();
            return handle;
        }

        AudioSource TakeVoice(SoundCategory category, AudioSource main, bool positioned)
        {
            if (_freeVoices.TryGetValue((category, positioned), out var free))
                while (free.Count > 0)
                    if (free.Pop() is var v && v != null) return v;

            var voice = AudioSourceCloner.Clone(main, main.transform.parent ?? transform, $"{category}{(positioned ? "Positioned" : "Controlled")}Voice");
            voice.Stop();   // the clone of a source set to play on awake starts by itself
            if (positioned && Is2D(voice)) voice.spatialBlend = 1f;
            return voice;
        }

        // A blend curve starts at 0 on a source that is 2D up close and 3D far away.
        static bool Is2D(AudioSource src)
            => src.spatialBlend <= 0f && src.GetCustomCurve(AudioSourceCurveType.SpatialBlend) is not { length: > 1 };

        static void PlaceVoice(AudioSource voice, AudioSource main, SoundEntry entry, Vector3 position)
        {
            voice.transform.position = position;
            voice.minDistance = entry.minDistance > 0f ? entry.minDistance : main.minDistance;
            voice.maxDistance = Mathf.Max(voice.minDistance, entry.maxDistance > 0f ? entry.maxDistance : main.maxDistance);
        }

        void StartRunner()
        {
            if (isActiveAndEnabled) _runner ??= StartCoroutine(Run());
        }

        // A coroutine and not Update: a subclass that declares its own Update would hide it.
        IEnumerator Run()
        {
            while (_handles.Count > 0 || Recovery.HasLoops)
            {
                yield return null;
                if (Recovery.Tick()) NotifyRecovered();
                // Listeners of Ended may add handles or stop others: nothing leaves the list until the sweep.
                for (int i = 0; i < _handles.Count; i++) _handles[i].Tick(Time.unscaledDeltaTime, Recovery.CheckPending);
                SweepHandles();
            }
            _runner = null;
        }

        void SweepHandles()
        {
            for (int i = _handles.Count - 1; i >= 0; i--)
            {
                var h = _handles[i];
                if (!h.IsEnded) continue;
                _handles.RemoveAt(i);
                if (h.Source == null) continue;
                h.Source.clip = null;   // let the clip unload
                var key = (h.Category, h.Positioned);
                if (!_freeVoices.TryGetValue(key, out var free)) _freeVoices[key] = free = new();
                free.Push(h.Source);
            }
        }

        void StopHandles()
        {
            _stoppingHandles = true;    // a listener of Ended must not start another sound now
            for (int i = 0; i < _handles.Count; i++) _handles[i].Stop();
            SweepHandles();
            _stoppingHandles = false;

            if (_runner != null) StopCoroutine(_runner);
            _runner = null;
        }

        // ---------------- Recovery ----------------

        /// <summary>Called after loops or controlled sounds were restarted, e.g. to restart your own sources.</summary>
        protected virtual void OnAudioRecovered() { }

        // The engine restarted (headphones, another output device) and every source lost its sound.
        internal void HandleConfigurationChanged(bool deviceWasChanged)
        {
            LoadPersistedSettings();   // before anything sounds again
            if (Recovery.OnConfigurationChanged()) NotifyRecovered();
        }

        // An override that throws must not end the coroutine that updates every sound.
        void NotifyRecovered()
        {
            try { OnAudioRecovered(); }
            catch (Exception e) { Debug.LogException(e, this); }
        }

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
            if (IsCategoryPaused(category)) voice.Pause();
            main.Stop();

            _fadeOut[category] = StartCoroutine(FadeOut(category, voice, from, seconds));
        }

        AudioSource FadeVoice(SoundCategory category, AudioSource main)
        {
            if (_fadeVoice.TryGetValue(category, out var v) && v != null) return v;
            v = AudioSourceCloner.Clone(main, main.transform.parent ?? transform, $"{category}FadeVoice");
            _fadeVoice[category] = v;
            return v;
        }

        float LoopTarget(SoundCategory c) => (_loopVolume.TryGetValue(c, out var v) ? v : 1f) * CategoryGain(c);

        // Fades wait while their category is paused.
        float FadeStep(SoundCategory c) => IsCategoryPaused(c) ? 0f : Time.unscaledDeltaTime;

        IEnumerator FadeIn(SoundCategory category, AudioSource src, float seconds)
        {
            for (float t = 0f; t < seconds; t += FadeStep(category))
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
            for (float t = 0f; t < seconds; t += FadeStep(category))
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
