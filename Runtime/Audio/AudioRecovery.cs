using System.Collections.Generic;
using UnityEngine;

namespace ErccDev.Foundation.Audio
{
    /// <summary>
    /// Brings loops and controlled sounds back after a device change or an interruption. The manager calls
    /// <see cref="Tick"/> every frame while there is something to watch, and forwards the two triggers.
    /// </summary>
    internal sealed class AudioRecovery
    {
        private const float LateCheckDelay = 0.5f;   // some devices take the audio back a moment after the app resumes
        private const int   None = -1;

        private readonly Dictionary<SoundCategory, PlaybackMemory> _loops = new();
        private readonly HashSet<SoundCategory> _pausedCategories;   // the manager's own set
        private readonly List<AudioHandle>      _handles;            // the manager's own list

        private int    _checkAfterFrame = None;
        private double _lateCheckAt     = None;
        private bool   _suspended;

        public AudioRecovery(HashSet<SoundCategory> pausedCategories, List<AudioHandle> handles)
        {
            _pausedCategories = pausedCategories;
            _handles          = handles;
        }

        public bool HasLoops => _loops.Count > 0;

        /// <summary>A check is still to come: a sound that went silent may not have finished.</summary>
        public bool CheckPending => _suspended || _checkAfterFrame != None || _lateCheckAt != None;

        public void AddLoop(SoundCategory category, AudioSource source) => _loops[category] = new PlaybackMemory(source);
        public void RemoveLoop(SoundCategory category)                  => _loops.Remove(category);

        // ---------- Triggers ----------

        /// <summary>The engine restarted: checks now and on the next frame. True when something was restarted.</summary>
        public bool OnConfigurationChanged()
        {
            _checkAfterFrame = Time.frameCount;
            return RestartLost(engineRestarted: true);
        }

        /// <summary>The app goes to the background: what falls silent from here on is not the game's doing.</summary>
        public void OnSuspended() => _suspended = true;

        /// <summary>The app is back: checks on the next frame, and again a moment later. Ignored if it never left (Unity also says so at startup).</summary>
        public void OnResumed()
        {
            if (!_suspended) return;
            _suspended       = false;
            _checkAfterFrame = Time.frameCount;
            _lateCheckAt     = Time.realtimeSinceStartupAsDouble + LateCheckDelay;   // unscaledTime still jumps on the first frame back
        }

        public void CancelChecks()
        {
            _suspended       = false;
            _checkAfterFrame = None;
            _lateCheckAt     = None;
        }

        // ---------- Every frame ----------

        /// <summary>Runs the check that is due, then stores what every sound is doing. True when something was restarted.</summary>
        public bool Tick()
        {
            bool restarted = CheckIsDue() && RestartLost(engineRestarted: false);

            bool pending = CheckPending;
            foreach (var loop in _loops) loop.Value.Sample(_pausedCategories.Contains(loop.Key), pending);
            for (int i = 0; i < _handles.Count; i++)
                if (!_handles[i].IsEnded) _handles[i].Memory.Sample(_handles[i].IsPaused, pending);
            return restarted;
        }

        private bool CheckIsDue()
        {
            bool due = false;
            if (_checkAfterFrame != None && Time.frameCount > _checkAfterFrame)              { _checkAfterFrame = None; due = true; }
            if (_lateCheckAt != None && Time.realtimeSinceStartupAsDouble >= _lateCheckAt) { _lateCheckAt = None;     due = true; }
            return due;
        }

        private bool RestartLost(bool engineRestarted)
        {
            bool restarted = false;
            foreach (var loop in _loops) restarted |= loop.Value.Restart(_pausedCategories.Contains(loop.Key), engineRestarted);
            for (int i = 0; i < _handles.Count; i++)
                if (!_handles[i].IsEnded) restarted |= _handles[i].Memory.Restart(_handles[i].IsPaused, engineRestarted);
            return restarted;
        }
    }
}
