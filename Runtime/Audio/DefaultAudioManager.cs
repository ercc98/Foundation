using UnityEngine;

namespace ErccDev.Foundation.Audio
{
    /// <summary>Audio manager that works when added: it creates the category sources you leave empty. Assign only your sound groups.</summary>
    [AddComponentMenu("ErccDev/Audio/Audio Manager")]
    public class DefaultAudioManager : AudioManagerBase
    {
        /// <summary>The running manager. Null when there is none, or when another subclass is the manager.</summary>
        public static DefaultAudioManager Instance => Current as DefaultAudioManager;

        /// <summary>Creates the missing sources, then starts the manager. Overrides must call <c>base.Awake()</c>.</summary>
        protected override void Awake()
        {
            // A duplicate is about to destroy itself: it needs no sources.
            if (Current == null || Current == this) AudioSourceSetup.CreateMissing(this);
            base.Awake();
        }
    }
}
