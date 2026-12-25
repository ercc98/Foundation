using TMPro;
using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>A look: colours, shapes and fonts. Whatever is left empty keeps what the prefab has.</summary>
    [CreateAssetMenu(fileName = "UiTheme", menuName = "ErccDev/UI/Theme")]
    public class UiTheme : ScriptableObject
    {
        public UiPalette     palette;
        public UiStyle       style;
        public TMP_FontAsset displayFont, bodyFont;
        public UiMotion      motion = new();
    }
}
