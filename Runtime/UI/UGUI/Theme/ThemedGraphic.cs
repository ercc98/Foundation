using UnityEngine;
using UnityEngine.UI;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>Colours a graphic by token and gives an Image the style's sprite for its slot.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Graphic))]
    public class ThemedGraphic : MonoBehaviour
    {
        [SerializeField] private UiColorToken token;
        [SerializeField] private UiSpriteSlot slot;

        private readonly UiThemeLink _link = new();
        private Graphic _graphic;

        public UiColorToken Token { get => token; set { token = value; if (isActiveAndEnabled) Apply(); } }
        public UiSpriteSlot Slot  { get => slot;  set { slot  = value; if (isActiveAndEnabled) Apply(); } }

        private void OnEnable()                => _link.Bind(this, Apply);
        private void OnDisable()               => _link.Unbind();
        private void OnTransformParentChanged() { if (isActiveAndEnabled) _link.Bind(this, Apply); }

        private void Apply()
        {
            var theme = _link.Theme;
            if (!theme) return;
            if (!_graphic) _graphic = GetComponent<Graphic>();

            var art = GetComponent<ThemedArt>();
            if (theme.palette && !(art && art.KeepsColours))
            {
                var color = theme.palette.Get(token);
                if (_graphic.color != color) _graphic.color = color;
            }

            var sprite = theme.style ? theme.style.Sprite(slot) : null;
            if (sprite && _graphic is Image image && image.sprite != sprite) image.sprite = sprite;
        }

        // For a widget that picks the colour of its parts.
        // A part with its own themed component gets the token, so the two never fight over the colour.
        internal static void Paint(Graphic part, UiColorToken token, UiPalette palette)
        {
            if (!part || part.TryGetComponent<ThemedArt>(out var art) && art.KeepsColours) return;

            if (part.TryGetComponent<ThemedGraphic>(out var graphic))   { if (graphic.Token != token) graphic.Token = token; }
            else if (part.TryGetComponent<ThemedText>(out var text))    { if (text.Token != token) text.Token = token; }

            var color = palette.Get(token);
            if (part.color != color) part.color = color;
        }
    }
}
