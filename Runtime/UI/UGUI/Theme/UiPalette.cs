using System;
using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>One colour per <see cref="UiColorToken"/>. Swap the asset to recolour a game.</summary>
    [CreateAssetMenu(fileName = "UiPalette", menuName = "ErccDev/UI/Palette")]
    public class UiPalette : ScriptableObject
    {
        [SerializeField] private Color[] colors = Array.Empty<Color>();

        /// <summary>The colour of a token; white when the asset was saved before the token existed.</summary>
        public Color Get(UiColorToken token) => (int)token < colors.Length ? colors[(int)token] : Color.white;

        public void Set(UiColorToken token, Color color)
        {
            Grow((int)token + 1);
            colors[(int)token] = color;
        }

        private void Grow(int length)
        {
            int old = colors.Length;
            if (length <= old) return;

            Array.Resize(ref colors, length);
            for (int i = old; i < length; i++) colors[i] = Color.white;
        }

        private void Reset() => Grow(Enum.GetValues(typeof(UiColorToken)).Length);
    }
}
