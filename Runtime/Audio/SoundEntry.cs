using System;
using UnityEngine;

namespace ErccDev.Foundation.Audio
{
    [Serializable]
    public class SoundEntry
    {
        public string id;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
        [Header("Optional randomization (SFX)")]
        [Range(0f, 0.5f)] public float volumeJitter = 0f; // +/- applied
        [Range(0f, 1f)]   public float pitchJitter  = 0f; // +/- around 1.0

        [Header("Optional variations")]
        [Tooltip("Extra clips for this id. Each play picks one of clip + variations at random, never the same one twice in a row.")]
        public AudioClip[] variations;

        [Tooltip("Seconds before this id can play again (0 = no limit). Stops a burst of hits from stacking.")]
        [Min(0f)] public float minInterval = 0f;

        [Header("Optional 3D range (PlayAt, PlayAttached)")]
        [Tooltip("Distance up to which the sound keeps its full volume (0 = the category source's Min Distance).")]
        [Min(0f)] public float minDistance = 0f;
        [Tooltip("Distance at which the sound stops getting quieter (0 = the category source's Max Distance).")]
        [Min(0f)] public float maxDistance = 0f;

        [NonSerialized] private AudioClip _lastPick;

        /// <summary>
        /// Clip for the next play: <see cref="clip"/> alone, or a random pick from clip + variations that avoids an
        /// immediate repeat. Empty slots are ignored. Null when there is no clip at all.
        /// </summary>
        public AudioClip PickClip()
        {
            int count = 1 + (variations?.Length ?? 0);
            if (count == 1) return clip;

            // Compare clips and not slots: a slot can be empty or hold the same clip as another.
            int options = 0;
            for (int i = 0; i < count; i++) if (IsOption(Slot(i))) options++;
            if (options == 0) return FirstClip();   // a single usable clip

            int pick = UnityEngine.Random.Range(0, options);
            for (int i = 0; i < count; i++)
                if (IsOption(Slot(i)) && pick-- == 0) return _lastPick = Slot(i);
            return null;
        }

        internal bool HasClip => FirstClip() != null;

        private AudioClip Slot(int i) => i == 0 ? clip : variations[i - 1];

        private bool IsOption(AudioClip c) => c != null && c != _lastPick;

        private AudioClip FirstClip()
        {
            if (clip != null || variations == null) return clip;
            foreach (var v in variations) if (v != null) return v;
            return null;
        }
    }
}
