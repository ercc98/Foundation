using TMPro;
using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>Colours a text by token and gives it the theme's font for its role.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(TMP_Text))]
    public class ThemedText : MonoBehaviour
    {
        [SerializeField] private UiColorToken token = UiColorToken.Ink;
        [SerializeField] private UiFontRole   role  = UiFontRole.Body;

        private readonly UiThemeLink _link = new();
        private TMP_Text _text;

        public UiColorToken Token { get => token; set { token = value; if (isActiveAndEnabled) Apply(); } }
        public UiFontRole   Role  { get => role;  set { role  = value; if (isActiveAndEnabled) Apply(); } }

        private void OnEnable()                => _link.Bind(this, Apply);
        private void OnDisable()               => _link.Unbind();
        private void OnTransformParentChanged() { if (isActiveAndEnabled) _link.Bind(this, Apply); }

        private void Apply()
        {
            var theme = _link.Theme;
            if (!theme) return;
            if (!_text) _text = GetComponent<TMP_Text>();

            if (theme.palette)
            {
                var color = theme.palette.Get(token);
                if (_text.color != color) _text.color = color;
            }

            var font = role == UiFontRole.Display ? theme.displayFont : theme.bodyFont;
            if (font && _text.font != font) _text.font = font;
        }
    }
}
