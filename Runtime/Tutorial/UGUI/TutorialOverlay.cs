using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ErccDev.Foundation.Core.Tutorial.UGUI
{
    /// <summary>
    /// A ready step UI (assign it as the runner's uiProvider): dims the screen around the step's TutorialTarget, with a
    /// frame, a hand and a text bubble. Any part can be left empty. A step without a target dims and blocks nothing, and so
    /// does one whose target is not there yet, so the player is never locked out.
    /// </summary>
    [AddComponentMenu("ErccDev/Tutorial/Tutorial Overlay")]
    public class TutorialOverlay : MonoBehaviour, ITutorialStepUI
    {
        [Header("Parts")]
        [SerializeField] TutorialDimmer dimmer;
        [SerializeField] RectTransform  frame;
        [SerializeField] RectTransform  bubble;
        [SerializeField] TMP_Text       label;
        [SerializeField] TutorialHand   hand;

        [Header("Buttons")]
        [Tooltip("Skips the step. Shown when the step is skippable.")]
        [SerializeField] Button skipButton;
        [Tooltip("Optional: ends the whole tutorial.")]
        [SerializeField] Button skipAllButton;
        [Tooltip("The runner the buttons act on. Empty = the one on this object or a parent.")]
        [SerializeField] TutorialRunnerBase runner;

        [Header("Look")]
        [Tooltip("Space around the target, in canvas units.")]
        [SerializeField] float padding = 16f;
        [SerializeField] bool  blockOutsideTaps = true;

        const float BubbleGap  = 40f;
        const float PulseSize  = 0.05f;
        const float PulseSpeed = 4f;

        internal float missingTargetWarningDelay = 5f;

        TutorialStep  _step;
        RectTransform _space;    // used without a dimmer
        Canvas        _canvas;
        float        _missingSince;
        bool         _warned;
        bool         _hasText;
        Vector3      _frameScale = Vector3.one;   // what a prefab variant set; the pulse multiplies it

        // ---------- Lifecycle ----------

        protected virtual void Awake()
        {
            if (!runner) runner = GetComponentInParent<TutorialRunnerBase>();
            if (frame) _frameScale = frame.localScale;
            if (!_step) HideParts();
        }

        protected virtual void OnEnable()
        {
            TutorialText.Changed += ShowText;
            if (skipButton)    skipButton.onClick.AddListener(SkipStep);
            if (skipAllButton) skipAllButton.onClick.AddListener(SkipAll);
            if (runner)        runner.Ended += OnEnded;
            ShowText();   // the language may have changed while disabled
        }

        protected virtual void OnDisable()
        {
            TutorialText.Changed -= ShowText;
            if (skipButton)    skipButton.onClick.RemoveListener(SkipStep);
            if (skipAllButton) skipAllButton.onClick.RemoveListener(SkipAll);
            if (runner)        runner.Ended -= OnEnded;
        }

        protected virtual void LateUpdate() => Layout();

        // ---------- ITutorialStepUI ----------

        public virtual void Show(TutorialStep step)
        {
            _step         = step;
            _missingSince = Time.unscaledTime;
            _warned       = false;
            ShowText();
            SetActive(skipButton, runner && !runner.Gated && step.skippable);
            SetActive(skipAllButton, runner && step.skippable);
            Layout();
        }

        public virtual void Hide()
        {
            _step = null;
            HideParts();
        }

        // A subclass of the runner may end it mid-step without calling Hide. A listener may have restarted it already.
        void OnEnded(TutorialEndReason reason)
        {
            if (!runner.CurrentStep) Hide();
        }

        // ---------- Buttons ----------

        void SkipStep()
        {
            if (runner) runner.NextStep();
        }

        void SkipAll()
        {
            if (runner) runner.SkipTutorial();
        }

        // ---------- Content ----------

        void ShowText()
        {
            if (!_step) return;
            var text = TutorialText.Get(_step);
            _hasText = !string.IsNullOrEmpty(text);
            if (label) label.text = text;
            if (bubble) SetActive(bubble.gameObject, _hasText);
        }

        void HideParts()
        {
            if (dimmer)
            {
                dimmer.SetHole(null);
                dimmer.enabled = false;
            }
            if (frame)  SetActive(frame.gameObject, false);
            if (bubble) SetActive(bubble.gameObject, false);
            if (hand)   hand.Stop();
            SetActive(skipButton, false);
            SetActive(skipAllButton, false);
        }

        // ---------- Layout ----------

        /// <summary>Follows the target: it may move, scroll, appear late or be destroyed.</summary>
        internal void Layout()
        {
            if (!_step) return;

            var space = LayoutSpace();
            if (!space) return;

            var  camera = EventCamera(space);
            bool wanted = !string.IsNullOrEmpty(_step.targetId);
            var  target = wanted ? TutorialTarget.Find(_step.targetId) : null;

            Rect? hole = null;
            if (target && target.TryGetScreenRect(out var screen) && OnScreen(screen))
            {
                var rect = ToLocal(space, screen, camera);
                hole = Rect.MinMaxRect(rect.xMin - padding, rect.yMin - padding, rect.xMax + padding, rect.yMax + padding);
                _missingSince = Time.unscaledTime;
            }
            else if (wanted) WarnWhenMissing();

            if (dimmer)
            {
                dimmer.raycastTarget = blockOutsideTaps;
                dimmer.enabled       = hole.HasValue;
                dimmer.SetHole(hole);
            }

            var safe = ToLocal(space, Screen.safeArea, camera);
            PlaceFrame(space, hole);
            PlaceHand(space, hole, wanted, safe);
            PlaceBubble(space, hole, safe);
        }

        void PlaceFrame(RectTransform space, Rect? hole)
        {
            if (!frame) return;
            SetActive(frame.gameObject, hole.HasValue);
            if (!(hole is Rect rect)) return;

            MoveTo(frame, space, rect.center);
            if (frame.sizeDelta != rect.size) frame.sizeDelta = rect.size;
            frame.localScale = _frameScale * (1f + PulseSize * Mathf.Abs(Mathf.Sin(Time.unscaledTime * PulseSpeed)));
        }

        void PlaceHand(RectTransform space, Rect? hole, bool wanted, Rect safe)
        {
            if (!hand) return;
            if (wanted && !hole.HasValue) { hand.Stop(); return; }   // nothing to point at yet

            var point  = space.TransformPoint(hole?.center ?? safe.center);
            var parent = hand.transform.parent;
            hand.Play(_step.handMotion, parent ? parent.InverseTransformPoint(point) : point);
        }

        void PlaceBubble(RectTransform space, Rect? hole, Rect safe)
        {
            if (!bubble || !_hasText) return;
            MoveTo(bubble, space, TutorialLayout.PlaceBubble(hole, bubble.rect.size, safe, BubbleGap));
        }

        void WarnWhenMissing()
        {
            if (_warned || Time.unscaledTime - _missingSince < missingTargetWarningDelay) return;
            _warned = true;
            Debug.LogWarning($"[{nameof(TutorialOverlay)}] No visible TutorialTarget with the id '{_step.targetId}' for the step '{_step.name}'.", this);
        }

        // ---------- Helpers ----------

        /// <summary>The space the layout is computed in: the dimmer's, or without one the canvas of another part.</summary>
        RectTransform LayoutSpace()
        {
            if (dimmer) return dimmer.rectTransform;
            if (_space) return _space;

            Component part   = frame ? frame : bubble ? bubble : hand;
            var       canvas = part ? part.GetComponentInParent<Canvas>(true) : null;
            return _space = canvas ? (RectTransform)canvas.rootCanvas.transform : null;
        }

        Camera EventCamera(RectTransform space)
        {
            if (!_canvas) _canvas = space.GetComponentInParent<Canvas>(true);
            var root = _canvas ? _canvas.rootCanvas : null;
            return root && root.renderMode != RenderMode.ScreenSpaceOverlay ? root.worldCamera : null;
        }

        // A hole off screen would block every tap, the scroll that brings the target in included.
        static bool OnScreen(Rect rect) => rect.Overlaps(new Rect(0f, 0f, Screen.width, Screen.height));

        static Rect ToLocal(RectTransform space, Rect screen, Camera camera)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(space, screen.min, camera, out var min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(space, screen.max, camera, out var max);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>Centers a rect on a point of the dimmer's space, whatever its pivot and parent.</summary>
        static void MoveTo(RectTransform rect, RectTransform space, Vector2 center)
        {
            var offset   = Vector2.Scale(rect.pivot - new Vector2(0.5f, 0.5f), rect.rect.size);
            var position = space.TransformPoint(center + offset);
            if (rect.position != position) rect.position = position;
        }

        static void SetActive(Button button, bool active)
        {
            if (button) SetActive(button.gameObject, active);
        }

        static void SetActive(GameObject go, bool active)
        {
            if (go.activeSelf != active) go.SetActive(active);
        }
    }
}
