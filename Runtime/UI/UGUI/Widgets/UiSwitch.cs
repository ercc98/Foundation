using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>
    /// A Toggle with a knob and an On/Off text, never colour alone. The knob slides across its parent: make that
    /// a rail with the padding the knob needs.
    /// </summary>
    [AddComponentMenu("ErccDev/UI/Switch")]
    public class UiSwitch : Toggle
    {
        [SerializeField] internal RectTransform knob;
        [SerializeField] internal TMP_Text label;
        [SerializeField] internal Graphic track;
        [SerializeField] private string onText = "On", offText = "Off";

        private readonly UiThemeLink _link = new();
        private Coroutine _slide;
        private bool _shown;

        /// <summary>The words for both states, for localization.</summary>
        public void SetTexts(string on, string off)
        {
            onText  = on;
            offText = off;
            Refresh();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            _shown = isOn;
            _link.Bind(this, Refresh);
            Place(_shown ? 1f : 0f);
        }

        protected override void OnDisable()
        {
            StopSlide();
            Place(isOn ? 1f : 0f);
            _link.Unbind();
            base.OnDisable();
        }

#if UNITY_EDITOR
        protected override void Reset()
        {
            base.Reset();
            transition       = Transition.None;
            toggleTransition = ToggleTransition.None;
        }
#endif

        public override void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) Tap();
            base.OnPointerClick(eventData);
        }

        public override void OnSubmit(BaseEventData eventData)
        {
            Tap();
            base.OnSubmit(eventData);
        }

        private void Tap()
        {
            if (IsActive() && IsInteractable()) UiFeedback.Play(_link.Theme, UiCue.Tap);
        }

        // Watched and not only listened to: SetIsOnWithoutNotify raises nothing.
        private void LateUpdate()
        {
            if (_shown == isOn) return;
            _shown = isOn;
            Refresh();

            StopSlide();
            if (!knob) return;
            float from = knob.anchorMin.x, to = _shown ? 1f : 0f;
            if (!Application.isPlaying) Place(to);
            else _slide = UiTween.Run(this, UiMotion.Of(_link.Theme).release, t => Place(Mathf.Lerp(from, to, UiTween.EaseOut(t))));
        }

        private void Place(float x)
        {
            if (!knob || knob.anchorMin.x == x && knob.anchorMax.x == x && knob.pivot.x == x) return;

            knob.anchorMin = new Vector2(x, knob.anchorMin.y);
            knob.anchorMax = new Vector2(x, knob.anchorMax.y);
            knob.pivot     = new Vector2(x, knob.pivot.y);
            knob.anchoredPosition = new Vector2(0f, knob.anchoredPosition.y);
        }

        private void StopSlide()
        {
            if (_slide != null) StopCoroutine(_slide);
            _slide = null;
        }

        private void Refresh()
        {
            var text = isOn ? onText : offText;
            if (label && label.text != text) label.text = text;
            // The words sit on the side the knob leaves free.
            var side = isOn ? HorizontalAlignmentOptions.Left : HorizontalAlignmentOptions.Right;
            if (label && label.horizontalAlignment != side) label.horizontalAlignment = side;

            var theme = _link.Theme;
            if (!theme || !theme.palette) return;
            Paint(track, theme.palette.Get(isOn ? UiColorToken.Active : UiColorToken.Track));
            Paint(label, theme.palette.Get(isOn ? UiColorToken.ActiveInk : UiColorToken.InkSoft));
        }

        private static void Paint(Graphic part, Color color)
        {
            if (part && part.color != color) part.color = color;
        }
    }
}
