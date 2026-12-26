using System.Globalization;
using TMPro;
using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>A number that counts up to its value.</summary>
    [AddComponentMenu("ErccDev/UI/Counter")]
    public class UiCounter : MonoBehaviour
    {
        private const float Seconds = .9f;

        [SerializeField] private TMP_Text text;

        private Coroutine _count;
        private float _value;
        private string _format;

        /// <summary>Counts from zero to <paramref name="value"/>.</summary>
        public void Play(float value, string format = "{0:0}")
        {
            Stop();
            _value  = value;
            _format = format;
            _count  = UiTween.Run(this, Seconds, t => Show(t < 1f ? value * UiTween.EaseOut(t) : value, format));
        }

        public void Set(float value, string format = "{0:0}")
        {
            Stop();
            _value  = value;
            _format = format;
            Show(value, format);
        }

        private void OnDisable()
        {
            if (_count == null) return;
            Stop();
            Show(_value, _format);
        }

        private void Stop()
        {
            if (_count != null) StopCoroutine(_count);
            _count = null;
        }

        private void Show(float value, string format)
        {
            if (!text) text = GetComponent<TMP_Text>();
            if (text) text.text = string.Format(CultureInfo.CurrentCulture, format, value);
        }
    }
}
