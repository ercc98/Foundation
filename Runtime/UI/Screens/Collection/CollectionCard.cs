using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ErccDev.Foundation.Core.Collection;
using ErccDev.Foundation.UI.UGUI;

namespace ErccDev.Foundation.UI.Screens
{
    /// <summary>One card of a <see cref="CollectionScreen"/>. Every part is optional.</summary>
    [AddComponentMenu("ErccDev/UI/Collection Card")]
    public class CollectionCard : MonoBehaviour
    {
        [SerializeField] internal Button button;
        [SerializeField] internal TMP_Text title, how, state;
        [SerializeField] internal Image icon;
        [SerializeField] internal UiProgressBar progress;
        [Tooltip("Owned when the entry is owned.")]
        [SerializeField] internal Graphic back;
        [Tooltip("Shown while the entry is not owned.")]
        [SerializeField] internal GameObject lockMark;
        [Tooltip("The icon of a hidden entry that was not discovered.")]
        [SerializeField] internal Color hiddenTint = new(0f, 0f, 0f, .6f);

        private UiTint _back;
        private Color _iconColor;
        private bool _captured;

        internal CollectionEntryDefinition Entry { get; set; }

        internal void Fill(CollectionCardInfo info, bool secret, UiPalette palette)
        {
            Line(title, info.title);
            Line(how, info.how);
            Line(state, info.state);

            if (icon)
            {
                if (!_captured)
                {
                    _captured  = true;
                    _iconColor = icon.color;
                }
                icon.sprite = info.icon;
                icon.color  = secret ? hiddenTint : _iconColor;
                icon.gameObject.SetActive(info.icon);
            }

            if (progress)
            {
                progress.gameObject.SetActive(info.showProgress);
                progress.Set(info.progress01);
            }

            if (lockMark) lockMark.SetActive(!info.owned);

            _back ??= new UiTint(back);
            _back.Set(info.owned, UiColorToken.Owned, palette);
        }

        private static void Line(TMP_Text text, string value)
        {
            if (!text) return;
            text.text = value;
            text.gameObject.SetActive(!string.IsNullOrEmpty(value));
        }
    }
}
