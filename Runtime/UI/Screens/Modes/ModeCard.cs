using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;

namespace ErccDev.Foundation.UI.Screens
{
    /// <summary>One card of a <see cref="ModeScreen"/>. Every part is optional.</summary>
    [AddComponentMenu("ErccDev/UI/Mode Card")]
    public class ModeCard : MonoBehaviour
    {
        [SerializeField] internal TMP_Text title, text, how, price;
        [Tooltip("The art goes to whichever the card has.")]
        [SerializeField] internal Image art;
        [SerializeField] internal UiShape shape;
        [Tooltip("The chip of a mode that is not open, with its lock and its coin.")]
        [SerializeField] internal GameObject chip, lockMark, coin;
        [Tooltip("Turned by the card tilt of the style.")]
        [SerializeField] internal RectTransform tilted;
        [SerializeField] internal Color dimTint = new(.55f, .55f, .55f, 1f);

        private Color _artColor, _shapeColor;
        private bool _captured;

        internal void Fill(ModeInfo info, UiStyle style, string priceFormat)
        {
            bool open = info.state == ModeState.Open;
            Line(title, info.title);
            Line(text, open ? info.text : null);
            Line(how, open ? null : info.how);

            bool priced = !open && info.cost > 0, locked = info.state == ModeState.Locked;
            Line(price, priced ? string.Format(priceFormat, info.cost) : null);
            if (coin)     coin.SetActive(priced);
            if (lockMark) lockMark.SetActive(locked);
            if (chip)     chip.SetActive(priced || locked);

            Capture();
            if (art)
            {
                art.sprite  = info.art;
                art.enabled = info.art;
                art.color   = open ? _artColor : _artColor * dimTint;
            }
            if (shape)
            {
                shape.Art   = info.art;
                shape.color = open ? _shapeColor : _shapeColor * dimTint;
            }

            if (tilted && style) tilted.localRotation = Quaternion.Euler(0f, 0f, style.cardTilt);
        }

        private void Capture()
        {
            if (_captured) return;
            _captured = true;
            if (art)   _artColor   = art.color;
            if (shape) _shapeColor = shape.color;
        }

        private static void Line(TMP_Text line, string value)
        {
            if (!line) return;
            line.text = value;
            line.gameObject.SetActive(!string.IsNullOrEmpty(value));
        }
    }
}
