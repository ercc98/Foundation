using UnityEngine;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;

namespace ErccDev.Foundation.UI.Screens
{
    /// <summary>
    /// Gives a part another token and back to its own. Created before the first change, so it remembers the token of
    /// its themed component, or the colour of a part without one.
    /// </summary>
    internal sealed class UiTint
    {
        private readonly Graphic _part;
        private readonly UiColorToken? _token;
        private readonly Color _color;

        public UiTint(Graphic part)
        {
            _part = part;
            if (!part) return;

            _color = part.color;
            if (part.TryGetComponent<ThemedGraphic>(out var graphic)) _token = graphic.Token;
            else if (part.TryGetComponent<ThemedText>(out var text))  _token = text.Token;
        }

        public void Set(bool on, UiColorToken token, UiPalette palette)
        {
            if (!_part || !palette) return;

            if (on) ThemedGraphic.Paint(_part, token, palette);
            else if (_token.HasValue) ThemedGraphic.Paint(_part, _token.Value, palette);
            else _part.color = _color;
        }
    }
}
