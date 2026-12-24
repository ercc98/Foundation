using UnityEngine;

namespace ErccDev.Foundation.Core.Haptics
{
    /// <summary>Plays one preset; wire <see cref="Play"/> to a Button.onClick or any UnityEvent.</summary>
    [AddComponentMenu("ErccDev/Haptics/Haptic Feedback")]
    public class HapticFeedback : MonoBehaviour
    {
        [SerializeField] HapticPreset preset;

        public void Play() => HapticsService.Play(preset);
    }
}
