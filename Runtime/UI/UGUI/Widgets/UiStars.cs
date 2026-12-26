using UnityEngine;
using UnityEngine.UI;

namespace ErccDev.Foundation.UI.UGUI
{
    public enum UiStarReveal { Pop, Wipe }

    /// <summary>Reveals the earned marks one by one. The marks are the lit images, over whatever shows an empty one.</summary>
    [AddComponentMenu("ErccDev/UI/Stars")]
    public class UiStars : MonoBehaviour
    {
        private const float PopFrom = 2.2f;

        [SerializeField] internal Image[] marks;
        public UiStarReveal reveal;
        public float delay = .25f, every = .2f, each = .32f;

        private readonly UiThemeLink _link = new();
        private Coroutine[] _tweens;
        private Vector3[] _scales;

        private void OnEnable() => _link.Bind(this, () => { });

        private void OnDisable()
        {
            Stop();
            _link.Unbind();
        }

        /// <summary>Shows <paramref name="earned"/> marks, from none to all of them.</summary>
        public void Play(int earned)
        {
            if (marks == null) return;
            Stop();

            earned  = Mathf.Clamp(earned, 0, marks.Length);
            _tweens = new Coroutine[earned];
            _scales = new Vector3[earned];
            for (int i = 0; i < marks.Length; i++)
                if (marks[i]) marks[i].gameObject.SetActive(i < earned);
            for (int i = 0; i < earned; i++) Reveal(i);
        }

        private void Reveal(int index)
        {
            var mark = marks[index];
            if (!mark) return;

            var scale = _scales[index] = mark.rectTransform.localScale;
            var how   = reveal;
            float overshoot = UiMotion.Of(_link.Theme).overshoot;
            float wait = delay + index * every, total = wait + each;

            if (how == UiStarReveal.Wipe)
            {
                mark.type       = Image.Type.Filled;
                mark.fillMethod = Image.FillMethod.Vertical;
                mark.fillOrigin = (int)Image.OriginVertical.Top;
            }

            _tweens[index] = UiTween.Run(this, total, t =>
            {
                float local = each > 0f ? Mathf.Clamp01((t * total - wait) / each) : t < 1f ? 0f : 1f;
                if (how == UiStarReveal.Wipe) mark.fillAmount = local;
                else mark.rectTransform.localScale = local <= 0f ? Vector3.zero
                    : scale * Mathf.LerpUnclamped(PopFrom, 1f, UiTween.Back(local, overshoot));
            });
        }

        // Rest state: what was earned, fully shown.
        private void Stop()
        {
            if (_tweens == null) return;
            for (int i = 0; i < _tweens.Length; i++)
            {
                if (_tweens[i] != null) StopCoroutine(_tweens[i]);
                if (!marks[i]) continue;
                marks[i].rectTransform.localScale = _scales[i];
                marks[i].fillAmount = 1f;
            }
            _tweens = null;
        }
    }
}
