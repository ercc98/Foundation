using UnityEngine;
using UnityEngine.Audio;

namespace ErccDev.Foundation.Audio
{
    /// <summary>Creates the category sources a manager lacks. An assigned source is never touched.</summary>
    internal static class AudioSourceSetup
    {
        public static void CreateMissing(AudioManagerBase manager)
        {
            Fill(manager, ref manager.ambientSource, SoundCategory.Ambient);
            Fill(manager, ref manager.musicSource,   SoundCategory.Music);
            Fill(manager, ref manager.sfxSource,     SoundCategory.SFX);
            Fill(manager, ref manager.uiSource,      SoundCategory.UI);
            Fill(manager, ref manager.voiceSource,   SoundCategory.Voice);
        }

        private static void Fill(AudioManagerBase manager, ref AudioSource source, SoundCategory category)
        {
            if (source != null) return;

            var go = new GameObject(category.ToString());
            go.transform.SetParent(manager.transform, false);

            source = go.AddComponent<AudioSource>();
            source.playOnAwake  = false;
            source.spatialBlend = 0f;
            if (manager.audioMixer != null) source.outputAudioMixerGroup = FindGroup(manager.audioMixer, category.ToString());
        }

        // FindMatchingGroups matches any part of the path, so "Music" also returns Music/Boss.
        // No group, or two with the same name: leave the source without one instead of guessing.
        private static AudioMixerGroup FindGroup(AudioMixer mixer, string name)
        {
            AudioMixerGroup found = null;
            foreach (var group in mixer.FindMatchingGroups(name))
            {
                if (group.name != name) continue;
                if (found != null) return null;
                found = group;
            }
            return found;
        }
    }
}
