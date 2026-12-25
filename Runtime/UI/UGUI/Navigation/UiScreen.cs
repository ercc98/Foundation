using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>
    /// One screen of a <see cref="ScreenNavigator"/>. It enters by playing the <see cref="UiEntrance"/>s under it and
    /// leaves as a whole, with the times of the theme.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UiScreen : MonoBehaviour
    {
        [Tooltip("The screen below stays visible, but blocked.")]
        [SerializeField] internal bool isOverlay;
        [Tooltip("Back opens this instead of closing.")]
        [SerializeField] internal UiScreen backTarget;
        [Tooltip("Selected only when a gamepad or keyboard is in use.")]
        [SerializeField] internal Selectable firstSelected;

        private CanvasGroup _group;
        private Coroutine _exit;
        private bool _leaving, _cut;
        private Vector2 _position;
        private Vector3 _scale;
        private float _alpha;

        public bool IsOverlay          => Overlay;
        public UiScreen BackTarget     => backTarget;
        public Selectable FirstSelected => firstSelected;

        internal virtual bool Overlay => isOverlay;
        internal bool Visible { get; private set; }

        private CanvasGroup Group => _group ? _group : _group = GetComponent<CanvasGroup>();

        protected internal virtual void OnShown()  { }
        protected internal virtual void OnHidden() { }
        /// <summary>True when the screen handled Back itself.</summary>
        protected internal virtual bool OnBack() => false;

        /// <summary>The screen left the stack (and was not only covered).</summary>
        internal virtual void OnRemoved() { }

        // ---------- Driven by the navigator ----------

        internal void Show()
        {
            if (Visible) return;
            Visible = true;

            Restore();
            gameObject.SetActive(true);
            var motion = UiMotion.Of(UiThemeLink.ThemeOf(this));
            foreach (var entrance in GetComponentsInChildren<UiEntrance>()) entrance.Play(motion);
            OnShown();
        }

        internal void Hide()
        {
            if (!Visible) return;
            Visible = false;
            Block(true);
            OnHidden();
            if (Visible) return;   // shown again from OnHidden

            var motion = UiMotion.Of(UiThemeLink.ThemeOf(this));
            var rect = transform as RectTransform;
            _position = rect ? rect.anchoredPosition : default;
            _scale    = transform.localScale;
            _alpha    = Group.alpha;
            _leaving  = true;

            _exit = UiTween.Run(this, motion.exit, t =>
            {
                Group.alpha = _alpha * (1f - t);
                transform.localScale = _scale * Mathf.Lerp(1f, motion.exitScale, t);
                if (rect) rect.anchoredPosition = _position + Vector2.left * (motion.exitSlide * t);
            }, () =>
            {
                _exit = null;
                gameObject.SetActive(false);
                Restore();
            });
        }

        internal void Block(bool blocked)
        {
            Group.blocksRaycasts = !blocked;
            Group.interactable   = !blocked;
        }

        // A parent disabled during the exit stops it before it deactivates the screen.
        protected virtual void OnEnable()
        {
            if (_cut && !Visible) StartCoroutine(Vanish());
            _cut = false;
        }

        protected virtual void OnDisable()
        {
            _cut = _exit != null;
            Restore();
        }

        // A frame later: nothing may be deactivated while its parent is being activated.
        private IEnumerator Vanish()
        {
            float alpha = Group.alpha;
            Group.alpha = 0f;
            yield return null;
            Group.alpha = alpha;
            if (!Visible) gameObject.SetActive(false);
        }

        private void Restore()
        {
            if (!_leaving) return;
            _leaving = false;
            if (_exit != null) StopCoroutine(_exit);
            _exit = null;

            Group.alpha = _alpha;
            transform.localScale = _scale;
            if (transform is RectTransform rect) rect.anchoredPosition = _position;
        }
    }
}
