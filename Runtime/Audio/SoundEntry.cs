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

        [NonSerialized] private int _lastPick = -1;

        /// <summary>Clip for the next play: <see cref="clip"/> alone, or a random pick from clip + variations that avoids an immediate repeat.</summary>
        public AudioClip PickClip()
        {
            int count = 1 + (variations?.Length ?? 0);
            if (count == 1) return clip;

            int i = UnityEngine.Random.Range(0, count);
            if (i == _lastPick) i = (i + UnityEngine.Random.Range(1, count)) % count;   // any other option, uniformly
            _lastPick = i;

            var picked = i == 0 ? clip : variations[i - 1];
            return picked != null ? picked : FirstClip();
        }

        // Empty slots in the inspector fall back to the first clip that exists.
        private AudioClip FirstClip()
        {
            if (clip != null) return clip;
            foreach (var v in variations) if (v != null) return v;
            return null;
        }
    }
}
