using UnityEngine;

namespace ErccDev.Foundation.Audio
{
    /// <summary>Makes extra voices that sound like an existing AudioSource.</summary>
    internal static class AudioSourceCloner
    {
        /// <summary>
        /// Instantiate keeps everything on the source's GameObject, but cloning a GameObject that holds the manager or
        /// other sources would duplicate them. Those get a child with a new source and a copy of its settings and
        /// Unity audio filters; other components (e.g. a script with OnAudioFilterRead) are not copied.
        /// </summary>
        public static AudioSource Clone(AudioSource src, Transform parent, string name)
        {
            bool alone = src.GetComponent<AudioManagerBase>() == null && src.GetComponents<AudioSource>().Length == 1;
            AudioSource v;
            if (alone)
            {
                v = Object.Instantiate(src, parent);
            }
            else
            {
                v = new GameObject().AddComponent<AudioSource>();
                v.transform.SetParent(src.transform, false);   // same position, and it follows the source
                CopySettings(src, v);
                CopyFilters(src.gameObject, v.gameObject);
            }
            v.name        = name;
            v.playOnAwake = false;
            return v;
        }

        // ---------- Settings ----------
        private static void CopySettings(AudioSource from, AudioSource to)
        {
            to.outputAudioMixerGroup = from.outputAudioMixerGroup;
            to.volume                = from.volume;
            to.pitch                 = from.pitch;
            to.priority              = from.priority;
            to.panStereo             = from.panStereo;
            to.spatialBlend          = from.spatialBlend;
            to.spatialize            = from.spatialize;
            to.spatializePostEffects = from.spatializePostEffects;
            to.reverbZoneMix         = from.reverbZoneMix;
            to.dopplerLevel          = from.dopplerLevel;
            to.spread                = from.spread;
            to.rolloffMode           = from.rolloffMode;
            to.minDistance           = from.minDistance;
            to.maxDistance           = from.maxDistance;
            to.velocityUpdateMode    = from.velocityUpdateMode;
            to.bypassEffects         = from.bypassEffects;
            to.bypassListenerEffects = from.bypassListenerEffects;
            to.bypassReverbZones     = from.bypassReverbZones;
            to.ignoreListenerPause   = from.ignoreListenerPause;
            to.ignoreListenerVolume  = from.ignoreListenerVolume;
            to.mute                  = from.mute;

            if (from.rolloffMode == AudioRolloffMode.Custom) CopyCurve(from, to, AudioSourceCurveType.CustomRolloff);
            CopyCurve(from, to, AudioSourceCurveType.SpatialBlend);
            CopyCurve(from, to, AudioSourceCurveType.ReverbZoneMix);
            CopyCurve(from, to, AudioSourceCurveType.Spread);
        }

        // A curve with one key is the plain value, already copied.
        private static void CopyCurve(AudioSource from, AudioSource to, AudioSourceCurveType type)
        {
            var curve = from.GetCustomCurve(type);
            if (curve != null && curve.length > 1) to.SetCustomCurve(type, curve);
        }

        // ---------- Filters ----------
        // In component order, which is the order Unity applies them.
        private static void CopyFilters(GameObject from, GameObject to)
        {
            foreach (var filter in from.GetComponents<Behaviour>())
            {
                Behaviour copy = filter switch
                {
                    AudioLowPassFilter f    => Copy(f, to.AddComponent<AudioLowPassFilter>()),
                    AudioHighPassFilter f   => Copy(f, to.AddComponent<AudioHighPassFilter>()),
                    AudioEchoFilter f       => Copy(f, to.AddComponent<AudioEchoFilter>()),
                    AudioDistortionFilter f => Copy(f, to.AddComponent<AudioDistortionFilter>()),
                    AudioChorusFilter f     => Copy(f, to.AddComponent<AudioChorusFilter>()),
                    AudioReverbFilter f     => Copy(f, to.AddComponent<AudioReverbFilter>()),
                    _                       => null
                };
                if (copy != null) copy.enabled = filter.enabled;
            }
        }

        private static Behaviour Copy(AudioLowPassFilter from, AudioLowPassFilter to)
        {
            to.cutoffFrequency   = from.cutoffFrequency;
            to.lowpassResonanceQ = from.lowpassResonanceQ;
            var curve = from.customCutoffCurve;
            if (curve != null && curve.length > 1) to.customCutoffCurve = curve;
            return to;
        }

        private static Behaviour Copy(AudioHighPassFilter from, AudioHighPassFilter to)
        {
            to.cutoffFrequency    = from.cutoffFrequency;
            to.highpassResonanceQ = from.highpassResonanceQ;
            return to;
        }

        private static Behaviour Copy(AudioEchoFilter from, AudioEchoFilter to)
        {
            to.delay      = from.delay;
            to.decayRatio = from.decayRatio;
            to.dryMix     = from.dryMix;
            to.wetMix     = from.wetMix;
            return to;
        }

        private static Behaviour Copy(AudioDistortionFilter from, AudioDistortionFilter to)
        {
            to.distortionLevel = from.distortionLevel;
            return to;
        }

        private static Behaviour Copy(AudioChorusFilter from, AudioChorusFilter to)
        {
            to.dryMix  = from.dryMix;
            to.wetMix1 = from.wetMix1;
            to.wetMix2 = from.wetMix2;
            to.wetMix3 = from.wetMix3;
            to.delay   = from.delay;
            to.rate    = from.rate;
            to.depth   = from.depth;
            return to;
        }

        private static Behaviour Copy(AudioReverbFilter from, AudioReverbFilter to)
        {
            to.reverbPreset = from.reverbPreset;
            if (from.reverbPreset != AudioReverbPreset.User) return to;   // the preset sets the rest

            to.dryLevel         = from.dryLevel;
            to.room             = from.room;
            to.roomHF           = from.roomHF;
            to.roomLF           = from.roomLF;
            to.decayTime        = from.decayTime;
            to.decayHFRatio     = from.decayHFRatio;
            to.reflectionsLevel = from.reflectionsLevel;
            to.reflectionsDelay = from.reflectionsDelay;
            to.reverbLevel      = from.reverbLevel;
            to.reverbDelay      = from.reverbDelay;
            to.hfReference      = from.hfReference;
            to.lfReference      = from.lfReference;
            to.diffusion        = from.diffusion;
            to.density          = from.density;
            return to;
        }
    }
}
