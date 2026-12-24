using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace ErccDev.Foundation.Audio.Editor
{
    /// <summary>
    /// Plays a clip in the Editor outside Play Mode. Unity's own preview is internal, so it is reached by name: if a
    /// version lacks it, <see cref="Available"/> is false and the other calls do nothing.
    /// </summary>
    internal sealed class ClipPreview
    {
        public static readonly ClipPreview Default = new(typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil"));

        private const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly MethodInfo _play, _stop;

        public ClipPreview(Type audioUtil)
        {
            _play = audioUtil?.GetMethod("PlayPreviewClip", Statics, null, new[] { typeof(AudioClip), typeof(int), typeof(bool) }, null);
            _stop = audioUtil?.GetMethod("StopAllPreviewClips", Statics, null, Type.EmptyTypes, null);
        }

        public bool Available => _play != null && _stop != null;

        /// <summary>Plays the clip as it is, from the start. Stops the previous preview.</summary>
        public void Play(AudioClip clip)
        {
            if (!Available || clip == null) return;
            Stop();
            _play.Invoke(null, new object[] { clip, 0, false });
        }

        public void Stop()
        {
            if (Available) _stop.Invoke(null, null);
        }
    }
}
