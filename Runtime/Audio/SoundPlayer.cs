using UnityEngine;

namespace ErccDev.Foundation.Audio
{
    /// <summary>Plays one sound without code: call <see cref="Play"/> from Button.onClick or an animation event, or turn on playOnEnable.</summary>
    [AddComponentMenu("ErccDev/Audio/Sound Player")]
    public class SoundPlayer : MonoBehaviour
    {
        [SoundId] [SerializeField] private string id;
        [SerializeField] private SoundCategory category = SoundCategory.UI;
        [SerializeField] private bool playOnEnable;

        private bool _started;
        private static bool _warned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _warned = false;

        // The first OnEnable of a scene may run before the manager's Awake: that play waits for Start.
        private void OnEnable() { if (_started) PlayIfAutomatic(); }

        private void Start()
        {
            _started = true;
            PlayIfAutomatic();
        }

        /// <summary>Plays the sound through the running manager, whatever its class. Without one it warns once.</summary>
        public void Play()
        {
            var manager = AudioManagerBase.Current;
            if (manager != null) { manager.Play(id, category); return; }

            if (_warned) return;
            _warned = true;
            Debug.LogWarning($"[Audio] '{id}' not played: there is no audio manager. Add one with GameObject > ErccDev > Audio > Audio Manager.", this);
        }

        private void PlayIfAutomatic() { if (playOnEnable) Play(); }
    }
}
