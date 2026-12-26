using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>One dot per card of a carousel, the current one wider. Only information: it catches no touches.
    /// A dot with an Outline gets the ring colour of the theme.</summary>
    [AddComponentMenu("ErccDev/UI/Page Dots")]
    public class UiPageDots : MonoBehaviour
    {
        [Tooltip("An inactive child, copied once per card.")]
        [SerializeField] internal Graphic dot;
        [SerializeField] internal float width = 13f, current = 32f;

        private readonly List<Graphic> _dots = new();
        private readonly UiThemeLink _link = new();
        private UiCarousel _carousel;

        public void Bind(UiCarousel carousel)
        {
            Unbind();
            _carousel = carousel;
            if (_carousel) _carousel.Changed += Show;
            Refresh();
        }

        private void OnEnable()  => _link.Bind(this, Refresh);
        private void OnDisable() => _link.Unbind();
        private void OnDestroy() => Unbind();

        private void LateUpdate()
        {
            if (_carousel && _carousel.Count != _dots.Count) Refresh();
        }

        private void Unbind()
        {
            if (_carousel) _carousel.Changed -= Show;
            _carousel = null;
        }

        private void Refresh()
        {
            if (!_carousel || !dot) return;

            while (_dots.Count > _carousel.Count)
            {
                var spare = _dots[_dots.Count - 1];
                _dots.RemoveAt(_dots.Count - 1);
                if (!spare) continue;
                spare.gameObject.SetActive(false);
                Destroy(spare.gameObject);
            }

            while (_dots.Count < _carousel.Count)
            {
                var made = Instantiate(dot, transform);
                made.gameObject.SetActive(true);
                _dots.Add(made);
            }

            Show(_carousel.Index);
        }

        private void Show(int index)
        {
            var theme = UiThemeLink.ThemeOf(this);
            for (int i = 0; i < _dots.Count; i++)
            {
                var shown = _dots[i];
                bool on = i == index;

                var size = shown.rectTransform.sizeDelta;
                size.x = on ? current : width;
                shown.rectTransform.sizeDelta = size;
                if (shown.TryGetComponent<LayoutElement>(out var layout)) layout.preferredWidth = size.x;

                if (!theme || !theme.palette) continue;

                ThemedGraphic.Paint(shown, on ? UiColorToken.DotOn : UiColorToken.Dot, theme.palette);
                if (shown.TryGetComponent<Outline>(out var ring)) ring.effectColor = theme.palette.Get(UiColorToken.DotRing);
            }
        }
    }
}
