using System;
using UnityEngine;

namespace ErccDev.Foundation.Audio
{
    /// <summary>Playback state of one controlled sound. The manager ticks it and takes the source back once it ends.</summary>
    internal sealed class AudioHandle : IAudioHandle
    {
        private readonly float _baseVolume, _basePitch;   // entry values, variation included
        private readonly Func<float> _gain;               // category and master volume
        private float _volume = 1f, _pitch = 1f;
        private float _fadeTotal, _fadeLeft;
        private bool  _paused, _categoryPaused;
        private Transform _target;                        // followed while it is alive and active
        private Vector3   _position;
        private AudioEndReason _reason;
        private Action<AudioEndReason> _ended;

        internal readonly AudioSource   Source;
        internal readonly SoundCategory Category;
        internal readonly bool          Positioned;       // has a place in the world
        internal readonly PlaybackMemory Memory;          // for AudioRecovery

        /// <summary>A handle for a sound that never started.</summary>
        internal static AudioHandle NotPlayed() => new();

        private AudioHandle() { IsEnded = true; _reason = AudioEndReason.NotPlayed; }

        internal AudioHandle(AudioSource source, SoundCategory category, float volume, float pitch, Func<float> gain, bool categoryPaused,
                             Vector3? position = null, Transform target = null)
        {
            Source      = source;
            Category    = category;
            _baseVolume = volume;
            _basePitch  = pitch;
            _gain       = gain;
            Positioned  = position.HasValue;
            _position   = position.GetValueOrDefault();
            _target     = target;
            Memory      = new PlaybackMemory(source);

            Apply();
            Source.Play();
            SetCategoryPaused(categoryPaused);
        }

        // ---------- IAudioHandle ----------
        public bool IsEnded   { get; private set; }
        public bool IsPaused  => !IsEnded && (_paused || _categoryPaused);
        public bool IsPlaying => !IsEnded && !IsPaused;

        public float Volume { get => _volume; set { _volume = Mathf.Clamp01(value);          Apply(); } }
        public float Pitch  { get => _pitch;  set { _pitch  = Mathf.Clamp(value, 0.01f, 3f); Apply(); } }

        public void Pause()  => SetPaused(true, _categoryPaused);
        public void Resume() => SetPaused(false, _categoryPaused);

        public void Stop(float fadeSeconds = 0f)
        {
            if (IsEnded) return;
            if (fadeSeconds <= 0f || IsPaused) { End(AudioEndReason.Stopped); return; }
            if (_fadeTotal > 0f) return;   // already fading out
            _fadeTotal = _fadeLeft = fadeSeconds;
        }

        public event Action<AudioEndReason> Ended
        {
            add    { if (IsEnded) Raise(value); else _ended += value; }
            remove => _ended -= value;
        }

        // ---------- Driven by the manager ----------
        internal void SetCategoryPaused(bool paused) => SetPaused(_paused, paused);

        /// <param name="checkPending">AudioRecovery may still restart a sound that went silent: do not end it yet.</param>
        internal void Tick(float deltaTime, bool checkPending)
        {
            if (IsEnded) return;
            if (Source == null) { End(AudioEndReason.Stopped); return; }
            if (Positioned && !Follow()) { End(AudioEndReason.Stopped); return; }

            if (!IsPaused)
            {
                bool listenerPaused = AudioListener.pause && !Source.ignoreListenerPause;
                bool mayComeBack    = checkPending && Memory.WasActive;
                if (!listenerPaused && !Source.isPlaying && !mayComeBack) { End(_fadeTotal > 0f ? AudioEndReason.Stopped : AudioEndReason.Completed); return; }
                if (_fadeTotal > 0f && (_fadeLeft -= deltaTime) <= 0f) { End(AudioEndReason.Stopped); return; }
            }
            Apply();
        }

        // ---------- Helpers ----------
        // False when a loop lost its target: nobody would be left to stop it.
        private bool Follow()
        {
            if (IsAlive(_target)) _position = _target.position;
            else if (_target is not null)
            {
                if (Source.loop) return false;
                _target = null;    // a pooled target may come back somewhere else
            }

            Source.transform.position = _position;    // also when fixed: the voice's parent may move
            return true;
        }

        internal static bool IsAlive(Transform target) => target != null && target.gameObject.activeInHierarchy;

        private void SetPaused(bool own, bool category)
        {
            bool was = IsPaused;
            _paused         = own;
            _categoryPaused = category;
            if (IsEnded || Source == null || was == IsPaused) return;
            if (IsPaused) Source.Pause();
            else          Source.UnPause();
        }

        private void Apply()
        {
            if (IsEnded || Source == null) return;
            float fade = _fadeTotal > 0f ? _fadeLeft / _fadeTotal : 1f;
            Source.volume = _baseVolume * _volume * fade * _gain();
            Source.pitch  = Mathf.Clamp(_basePitch * _pitch, 0.01f, 3f);
        }

        private void End(AudioEndReason reason)
        {
            IsEnded = true;
            _reason = reason;
            if (Source != null) Source.Stop();

            var listeners = _ended;
            _ended = null;
            Raise(listeners);
        }

        // Each listener runs on its own: one that throws is logged and the rest still get called.
        private void Raise(Action<AudioEndReason> listeners)
        {
            if (listeners == null) return;
            foreach (Action<AudioEndReason> listener in listeners.GetInvocationList())
            {
                try { listener(_reason); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }
    }
}
