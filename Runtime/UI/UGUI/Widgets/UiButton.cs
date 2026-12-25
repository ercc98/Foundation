using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ErccDev.Foundation.UI.UGUI
{
    public enum UiButtonKind { Advance, Secondary, Leave }

    public enum UiIconMotion { None, QuarterTurn, HalfTurn, SlideLeft, SlideRight, Grow }

    /// <summary>
    /// A themed Button. The root holds the touch area (<see cref="UiHitArea"/>); what is drawn are children with
    /// raycasts off, all optional. <see cref="Locked"/> looks grey and still answers; a button that must not answer
    /// uses <c>interactable</c>.
    /// </summary>
    [AddComponentMenu("ErccDev/UI/Button")]
    public class UiButton : Button
    {
        private const float PressScale = .96f, PeakScale = 1.035f, PeakAt = .45f, LipDrop = .65f, ShakeBy = 5f, SlideBy = 4f, GrowTo = 1.2f;

        private static readonly float[] Shake = { 0f, -1f, 1f, -1f, 1f, 0f };

        [SerializeField] private UiButtonKind kind;
        [SerializeField] private bool locked;
        [SerializeField] private UiCue cue = UiCue.Tap;

        [Header("Parts (optional)")]
        [SerializeField] internal Graphic face;
        [SerializeField] internal Graphic edge;
        [SerializeField] internal TMP_Text label;
        [SerializeField] internal Graphic icon;
        [SerializeField] internal UiIconMotion iconMotion;

        public UnityEvent onLocked = new();

        private readonly UiThemeLink _link = new();
        private Coroutine _press, _refuse;
        private bool _pressed, _posed, _iconPosed, _shaking;
        private Vector2 _facePosition, _iconPosition;
        private Vector3 _faceScale, _iconScale;
        private Quaternion _iconRotation;
        private float _shakeFrom;

        public UiButtonKind Kind { get => kind;   set { kind = value;   Refresh(); } }
        public bool Locked       { get => locked; set { locked = value; Refresh(); } }
        /// <summary>What a click sounds and feels like; a Back button uses <see cref="UiCue.Back"/>.</summary>
        public UiCue Cue         { get => cue;    set => cue = value; }

        protected UiTheme  Theme => _link.Theme;
        protected Graphic  Face  => face;
        protected Graphic  Edge  => edge;
        protected TMP_Text Label => label;
        protected Graphic  Icon  => icon;

        // ---------- Lifecycle ----------

        protected override void OnEnable()
        {
            base.OnEnable();
            _link.Bind(this, Refresh);
        }

        protected override void OnDisable()
        {
            Rest();
            _link.Unbind();
            base.OnDisable();
        }

        protected override void OnTransformParentChanged()
        {
            base.OnTransformParentChanged();
            if (isActiveAndEnabled) _link.Bind(this, Refresh);
        }

#if UNITY_EDITOR
        protected override void Reset()
        {
            base.Reset();
            transition = Transition.None;
        }
#endif

        // ---------- Input ----------

        public override void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !Answers()) return;
            base.OnPointerClick(eventData);
        }

        // Not base: it would invoke onClick before the press shows, and a click that changes screen would lose it.
        public override void OnSubmit(BaseEventData eventData)
        {
            if (!Answers()) return;

            Release();
            onClick.Invoke();
        }

        private bool Answers()
        {
            if (!IsActive() || !IsInteractable()) return false;

            if (locked)
            {
                Refuse();
                return false;
            }

            UiFeedback.Play(Theme, cue);
            return true;
        }

        private void Refuse()
        {
            UiFeedback.Play(Theme, UiCue.Locked);
            StopShake();
            if (face)
            {
                _shaking   = true;
                _shakeFrom = face.rectTransform.anchoredPosition.x;
                _refuse = UiTween.Run(this, UiMotion.Of(Theme).refuse, ShakeAt, StopShake);
            }
            onLocked.Invoke();
        }

        // ---------- Looks ----------

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            if (!Application.isPlaying)
            {
                Refresh();
                return;
            }

            bool pressed = state == SelectionState.Pressed;
            if (pressed && !_pressed)      Press();
            else if (!pressed && _pressed) Release();
            _pressed = pressed;

            // A CanvasGroup that blocks the screen also reports Disabled: only our own flag stops the animation.
            if (state == SelectionState.Disabled && !interactable) Rest();
            Refresh();
        }

        /// <summary>The raised look: the face sinks into its lip. 0 is at rest, 1 fully pressed.</summary>
        protected virtual void ApplyPress(float pressed01)
        {
            PoseFace(Drop * pressed01, Mathf.Lerp(1f, PressScale, pressed01));
            PoseIcon(pressed01);
        }

        /// <summary>The way back after a press, 0 to 1: up past its size and down again.</summary>
        protected virtual void ApplyRelease(float t01)
        {
            if (t01 < PeakAt)
            {
                float a = t01 / PeakAt;
                PoseFace(Drop * (1f - a), Mathf.Lerp(PressScale, PeakScale, a));
            }
            else PoseFace(0f, Mathf.Lerp(PeakScale, 1f, (t01 - PeakAt) / (1f - PeakAt)));

            PoseIcon(Mathf.Clamp01(2f * (1f - t01)));
        }

        private float Drop => Theme && Theme.style ? Theme.style.lip * LipDrop : 0f;

        private void Press()
        {
            StopPress();
            Capture();
            _press = UiTween.Run(this, UiMotion.Of(Theme).press, ApplyPress);
        }

        private void Release()
        {
            StopPress();
            Capture();
            _press = UiTween.Run(this, UiMotion.Of(Theme).release, ApplyRelease, () => ApplyPress(0f));
        }

        private void Capture()
        {
            if (_posed) return;
            _posed = true;

            if (face)
            {
                _facePosition = face.rectTransform.anchoredPosition;
                _faceScale    = face.rectTransform.localScale;
            }

            _iconPosed = icon && iconMotion != UiIconMotion.None;
            if (!_iconPosed) return;
            _iconPosition = icon.rectTransform.anchoredPosition;
            _iconScale    = icon.rectTransform.localScale;
            _iconRotation = icon.rectTransform.localRotation;
        }

        private void PoseFace(float drop, float scale)
        {
            if (!face) return;
            var rect = face.rectTransform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, _facePosition.y - drop);
            rect.localScale       = _faceScale * scale;
        }

        /// <summary>Moves the icon as its <see cref="UiIconMotion"/> says: 0 is at rest, 1 the furthest.</summary>
        protected void PoseIcon(float amount)
        {
            if (!_iconPosed || !icon) return;
            var rect = icon.rectTransform;
            switch (iconMotion)
            {
                case UiIconMotion.QuarterTurn: rect.localRotation = _iconRotation * Quaternion.Euler(0f, 0f, -90f * amount); break;
                case UiIconMotion.HalfTurn:    rect.localRotation = _iconRotation * Quaternion.Euler(0f, 0f, -180f * amount); break;
                case UiIconMotion.SlideLeft:   rect.anchoredPosition = _iconPosition + Vector2.left * (SlideBy * amount); break;
                case UiIconMotion.SlideRight:  rect.anchoredPosition = _iconPosition + Vector2.right * (SlideBy * amount); break;
                case UiIconMotion.Grow:        rect.localScale = _iconScale * Mathf.Lerp(1f, GrowTo, amount); break;
            }
        }

        private void ShakeAt(float t01)
        {
            float key = t01 * (Shake.Length - 1);
            int i = Mathf.Min((int)key, Shake.Length - 2);
            SetFaceX(_shakeFrom + Mathf.Lerp(Shake[i], Shake[i + 1], key - i) * ShakeBy);
        }

        private void SetFaceX(float x)
        {
            if (!face) return;
            var rect = face.rectTransform;
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
        }

        private void StopPress()
        {
            if (_press != null) StopCoroutine(_press);
            _press = null;
        }

        private void StopShake()
        {
            if (!_shaking) return;
            _shaking = false;
            if (_refuse != null) StopCoroutine(_refuse);
            _refuse = null;
            SetFaceX(_shakeFrom);
        }

        private void Rest()
        {
            StopShake();
            StopPress();
            _pressed = false;
            if (!_posed) return;

            ApplyPress(0f);
            _posed = false;
        }

        // ---------- Colours ----------

        private void Refresh()
        {
            var theme = Theme;
            if (!theme || !theme.palette) return;

            var (body, lip, ink) = locked || !interactable ? (UiColorToken.Disabled, UiColorToken.DisabledEdge, UiColorToken.DisabledInk)
                : kind switch
                {
                    UiButtonKind.Secondary => (UiColorToken.Secondary, UiColorToken.SecondaryEdge, UiColorToken.SecondaryInk),
                    UiButtonKind.Leave     => (UiColorToken.Leave, UiColorToken.LeaveEdge, UiColorToken.LeaveInk),
                    _                      => (UiColorToken.Advance, UiColorToken.AdvanceEdge, UiColorToken.AdvanceInk)
                };

            Paint(face, body, theme.palette);
            Paint(edge, lip, theme.palette);
            Paint(label, ink, theme.palette);
            Paint(icon, ink, theme.palette);
        }

        // A part with its own themed component gets the token, so the two never fight over the colour.
        private static void Paint(Graphic part, UiColorToken token, UiPalette palette)
        {
            if (!part || part.TryGetComponent<ThemedArt>(out var art) && art.KeepsColours) return;

            if (part.TryGetComponent<ThemedGraphic>(out var graphic))   { if (graphic.Token != token) graphic.Token = token; }
            else if (part.TryGetComponent<ThemedText>(out var text))    { if (text.Token != token) text.Token = token; }

            var color = palette.Get(token);
            if (part.color != color) part.color = color;
        }
    }
}
