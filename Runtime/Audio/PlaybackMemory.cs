using UnityEngine;

namespace ErccDev.Foundation.Audio
{
    /// <summary>
    /// What one source was doing in the last frame, to start it again when the audio engine drops it.
    /// Silence alone is no reason to restart: the game may have stopped the source itself.
    /// </summary>
    internal sealed class PlaybackMemory
    {
        private const float TailSeconds = 0.1f;   // a sound this close to its end is taken as finished

        private readonly AudioSource _source;
        private int _position;

        /// <summary>It was playing, or paused with its sound still loaded, in the last sample.</summary>
        public bool WasActive { get; private set; } = true;

        public PlaybackMemory(AudioSource source) => _source = source;

        /// <summary>Stores the current state. While a check is pending, a source that went silent is still remembered as active.</summary>
        public void Sample(bool paused, bool checkPending)
        {
            if (_source == null) { WasActive = false; return; }

            int  now     = _source.timeSamples;
            bool rewound = now == 0 && _position != 0 && !StartedOver;   // stopped, by the game or by the engine
            bool audible = _source.isPlaying;            // also true for a one-shot, which leaves the position at 0

            if (rewound || !(audible || paused || ListenerPaused))
            {
                if (checkPending && !AtEnd) return;
                WasActive = false;
            }
            else if (audible && now != _position) WasActive = true;
            _position = now;
        }

        /// <summary>Starts the source where it was if the engine dropped it. A paused one is loaded again but stays paused. True when it did.</summary>
        public bool Restart(bool paused, bool engineRestarted)
        {
            if (!WasActive || _source == null || _source.clip == null || _source.isPlaying) return false;

            if (paused || ListenerPaused)
            {
                // The engine leaves a dropped source at 0. For one that was paused at 0, only the event can tell.
                bool dropped = _source.timeSamples == 0 && (_position != 0 || engineRestarted);
                if (!dropped) return false;
            }
            else if (AtEnd) return false;

            _source.Play();   // stays silent while the listener is paused
            _source.timeSamples = Mathf.Min(_position, _source.clip.samples - 1);
            bool started = _source.isPlaying;   // false for a clip the engine lost, e.g. one made with AudioClip.Create
            if (paused) _source.Pause();
            return started;
        }

        private bool ListenerPaused => AudioListener.pause && !_source.ignoreListenerPause;

        private bool AtEnd => !_source.loop && (_source.clip == null || CanReachStart(TailSeconds));

        /// <summary>A loop now at 0 that was so close to its end in the last sample that it just began again.</summary>
        private bool StartedOver => _source.loop && _source.clip != null && CanReachStart(Time.unscaledDeltaTime + TailSeconds);

        private bool CanReachStart(float seconds)
        {
            int left = _source.pitch < 0f ? _position : _source.clip.samples - _position;
            return left <= seconds * _source.clip.frequency * Mathf.Abs(_source.pitch);
        }
    }
}
