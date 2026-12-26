using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>Shows the theme's art for a key in an Image: a sprite, or a prefab fitted to it.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Image))]
    public class ThemedArt : MonoBehaviour
    {
        [SerializeField, UiArtKey] private string key;
        [Tooltip("Shown when no art has this key. A text here gets the product name when the key is the logo.")]
        [SerializeField] internal GameObject placeholder;

        private readonly UiThemeLink _link = new();
        private Image _image;
        private GameObject _instance, _source;
        private Vector2 _size;
        private Vector3 _scale;
        // Saved: a reload must not forget the colour the Image had before this whitened it.
        [SerializeField, HideInInspector] private Color _authored;
        [SerializeField, HideInInspector] private bool _whitened;

        public string Key { get => key; set { key = value; if (isActiveAndEnabled) Apply(); } }

        /// <summary>The art has colours of its own: whoever colours this Image leaves it white.</summary>
        internal bool KeepsColours
            => TryResolve(UiThemeLink.ThemeOf(this), out var entry) && !entry.tint && (entry.sprite || entry.prefab);

        private void OnEnable()                          => _link.Bind(this, Apply);
        private void OnDisable()                         => _link.Unbind();
        private void OnTransformParentChanged()          { if (isActiveAndEnabled) _link.Bind(this, Apply); }
        private void OnRectTransformDimensionsChange()   => Fit();

        private bool TryResolve(UiTheme theme, out UiArtEntry entry)
        {
            entry = default;
            return theme && theme.art && !string.IsNullOrEmpty(key) && theme.art.TryGet(key, out entry);
        }

        private void Apply()
        {
            var theme = _link.Theme;
            if (!theme && !Application.isPlaying) return;   // keep the prefab as authored
            if (!_image) _image = GetComponent<Image>();

            bool found = TryResolve(theme, out var entry);
            var sprite = entry.prefab ? null : entry.sprite;

            if (sprite)
            {
                if (_image.sprite != sprite) _image.sprite = sprite;
                if (!_image.preserveAspect) _image.preserveAspect = true;
            }
            if (_image.enabled != (bool)sprite) _image.enabled = sprite;

            Colour(found && !entry.tint && (entry.sprite || entry.prefab));
            Spawn(entry.prefab);
            Stand(!found);
        }

        private void Colour(bool own)
        {
            if (own)
            {
                if (_image.color == Color.white) return;
                _authored    = _image.color;
                _whitened    = true;
                _image.color = Color.white;
            }
            else
            {
                if (_whitened)
                {
                    _whitened = false;
                    if (_image.color == Color.white) _image.color = _authored;   // unless someone coloured it since
                }
                if (TryGetComponent<ThemedGraphic>(out var graphic)) graphic.Token = graphic.Token;   // the token wins again
            }
        }

        private void Spawn(GameObject prefab)
        {
            if (!Application.isPlaying || prefab == _source) return;

            if (_instance) Destroy(_instance);
            _source   = prefab;
            _instance = prefab ? Instantiate(prefab, transform, false) : null;
            if (!_instance || _instance.transform is not RectTransform rect) return;

            _size  = rect.sizeDelta;
            _scale = rect.localScale;
            Fit();
        }

        // As large as it can be inside the Image without changing shape.
        private void Fit()
        {
            if (!_instance || _instance.transform is not RectTransform rect) return;
            var slot = ((RectTransform)transform).rect.size;

            if (_size.x > 0f && _size.y > 0f && slot.x > 0f && slot.y > 0f)
            {
                rect.anchorMin  = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
                rect.sizeDelta  = _size;
                rect.localScale = _scale * Mathf.Min(slot.x / _size.x, slot.y / _size.y);
            }
            else
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.sizeDelta = Vector2.zero;
            }
            rect.anchoredPosition = Vector2.zero;
        }

        private void Stand(bool shown)
        {
            if (!placeholder) return;
            if (placeholder.activeSelf != shown) placeholder.SetActive(shown);

            if (shown && key == UiArtKeys.Logo && placeholder.TryGetComponent<TMP_Text>(out var text) && text.text != Application.productName)
                text.text = Application.productName;
        }
    }
}
