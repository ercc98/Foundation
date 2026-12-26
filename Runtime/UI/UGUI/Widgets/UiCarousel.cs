using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>
    /// Cards side by side, one in the middle. The cards are the children of the ScrollRect's content and keep their own
    /// size; the padding is computed so the first and the last can be centred. No wrap-around.
    /// </summary>
    [AddComponentMenu("ErccDev/UI/Carousel")]
    [RequireComponent(typeof(ScrollRect))]
    public class UiCarousel : MonoBehaviour, IBeginDragHandler, IEndDragHandler
    {
        private const float Flick = 300f;   // units per second

        [SerializeField] internal float gap = 6f;
        [Header("Parts (optional)")]
        [SerializeField] internal UiButton previous;
        [SerializeField] internal UiButton next;

        private readonly List<RectTransform> _cards = new();
        private readonly List<float> _stops = new();
        private readonly HashSet<Button> _tapped = new();
        private ScrollRect _scroll;
        private Coroutine  _snap;
        private PointerEventData _drag;
        private float      _width, _last, _velocity;
        private int        _index, _target;
        private bool       _dragging, _wired, _built;

        /// <summary>The card nearest to the middle, also during a drag.</summary>
        public int Index => _index;
        public int Count => _cards.Count;

        public event Action<int> Changed;

        private ScrollRect Scroll => _scroll ? _scroll : _scroll = GetComponent<ScrollRect>();
        private RectTransform Viewport => Scroll.viewport ? Scroll.viewport : (RectTransform)transform;
        private float Offset => Scroll.content ? -Scroll.content.anchoredPosition.x : 0f;

        // ---------- Public API ----------

        /// <summary>Call after adding or removing cards. The card in the middle stays there.</summary>
        public void Refresh()
        {
            Wire();
            _built = true;
            var current = _index < _cards.Count ? _cards[_index] : null;

            _cards.Clear();
            var content = Scroll.content;
            if (content)
                foreach (Transform child in content)
                    if (child.gameObject.activeSelf && child is RectTransform card) _cards.Add(card);

            Layout();
            StopSnap();

            int at = current ? _cards.IndexOf(current) : -1;
            at = at >= 0 ? at : Mathf.Clamp(_index, 0, Mathf.Max(0, Count - 1));
            _target = at;
            Place(Count > 0 ? _stops[at] : 0f);
        }

        public void Go(int index, bool instant = false)
        {
            if (!_built) Refresh();
            if (Count == 0) return;

            _target = Mathf.Clamp(index, 0, Count - 1);
            StopSnap();
            Scroll.StopMovement();

            float from = Offset, to = _stops[_target];
            var motion = UiMotion.Of(UiThemeLink.ThemeOf(this));
            if (instant) Place(to);
            else _snap = UiTween.Run(this, motion.enter, t => Place(Mathf.Lerp(from, to, UiTween.EaseOut(t, motion.sharpness))));
        }

        public void Next()     => Go(_target + 1);
        public void Previous() => Go(_target - 1);

        // ---------- Drag ----------

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (ScreenNavigator.InputHolds > 0)
            {
                Scroll.OnEndDrag(eventData);   // it began first: now it ignores the rest of this drag
                return;
            }
            _drag = eventData;
            StopSnap();
            _dragging = true;
            _velocity = 0f;
            _last     = Offset;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_dragging) return;
            _dragging = false;
            Release(_velocity);
        }

        /// <summary>To the nearest card; a flick goes one further, never more.</summary>
        internal void Release(float velocity)
        {
            int to = Nearest(Offset);
            if (Mathf.Abs(velocity) > Flick) to += velocity > 0f ? 1 : -1;
            Go(to);
        }

        // ---------- Unity ----------

        protected virtual void Awake()
        {
            Scroll.horizontal = true;
            Scroll.vertical   = false;
            Scroll.inertia    = false;   // the snap is ours
            Scroll.scrollSensitivity = 0f;   // and the wheel would leave the cards between two
        }

        protected virtual void OnEnable()
        {
            if (!_built || Viewport.rect.width != _width) Refresh();
            else Go(_target, true);
        }

        protected virtual void OnDisable()
        {
            StopSnap();
            _dragging = false;
        }

        private void Update()
        {
            if (Count < 2 || !Answers()) return;

            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            if (keyboard?.leftArrowKey.wasPressedThisFrame == true || pad?.dpad.left.wasPressedThisFrame == true
                || pad?.leftStick.left.wasPressedThisFrame == true) Previous();
            else if (keyboard?.rightArrowKey.wasPressedThisFrame == true || pad?.dpad.right.wasPressedThisFrame == true
                     || pad?.leftStick.right.wasPressedThisFrame == true) Next();
        }

        private void LateUpdate()
        {
            if (Viewport.rect.width != _width)   // turned, or laid out for the first time
            {
                Refresh();
                return;
            }

            if (_dragging && ScreenNavigator.InputHolds > 0) Drop();

            if (_dragging)
            {
                float dt = Time.unscaledDeltaTime;
                if (dt > 0f) _velocity = Mathf.Lerp(_velocity, (Offset - _last) / dt, .5f);
                _last = Offset;
            }
            Follow();
        }

        // A curtain came over a drag: the finger is still down, but it moves nothing from here.
        private void Drop()
        {
            _dragging = false;
            Scroll.OnEndDrag(_drag);
            Go(Nearest(Offset));
        }

        // Not under a curtain, not while a popup blocks the screen, nor while the arrows belong to a slider or a text.
        private bool Answers()
        {
            if (ScreenNavigator.InputHolds > 0) return false;

            for (var node = transform; node; node = node.parent)
            {
                if (!node.TryGetComponent<CanvasGroup>(out var group)) continue;
                if (!group.interactable) return false;
                if (group.ignoreParentGroups) break;
            }

            var selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            return !selected || !selected.GetComponent<Slider>() && !selected.GetComponent<TMP_InputField>();
        }

        // ---------- Cards ----------

        private void Layout()
        {
            var content = Scroll.content;
            _width = Viewport.rect.width;
            _stops.Clear();
            if (!content) return;

            float first = Count > 0 ? _cards[0].rect.width : 0f, last = Count > 0 ? _cards[Count - 1].rect.width : 0f;
            float x = (_width - first) / 2f;

            content.anchorMin = Vector2.zero;
            content.anchorMax = new Vector2(0f, 1f);
            content.pivot     = new Vector2(0f, .5f);

            foreach (var card in _cards)
            {
                float wide = card.rect.width;   // the height stays the card's: it may stretch with the carousel
                card.anchorMin        = new Vector2(0f, card.anchorMin.y);
                card.anchorMax        = new Vector2(0f, card.anchorMax.y);
                card.pivot            = new Vector2(.5f, .5f);
                card.sizeDelta        = new Vector2(wide, card.sizeDelta.y);
                card.anchoredPosition = new Vector2(x + wide / 2f, 0f);
                _stops.Add(x + wide / 2f - _width / 2f);
                x += wide + gap;
                Listen(card);
            }

            content.sizeDelta = new Vector2(Count > 0 ? x - gap + (_width - last) / 2f : _width, 0f);
        }

        // A tap on a side card brings it to the middle. A drag cancels the tap by itself.
        private void Listen(RectTransform card)
        {
            if (!card.TryGetComponent<Button>(out var button) || !_tapped.Add(button)) return;
            button.onClick.AddListener(() =>
            {
                int at = _cards.IndexOf(card);
                if (at >= 0 && at != _index) Go(at);
            });
        }

        private void Wire()
        {
            if (_wired) return;
            _wired = true;

            if (previous) previous.onClick.AddListener(Previous);
            if (next)     next.onClick.AddListener(Next);
        }

        private void Place(float offset)
        {
            if (Scroll.content) Scroll.content.anchoredPosition = new Vector2(-offset, 0f);
            Follow();
        }

        private int Nearest(float offset)
        {
            int nearest = 0;
            for (int i = 1; i < _stops.Count; i++)
                if (Mathf.Abs(_stops[i] - offset) < Mathf.Abs(_stops[nearest] - offset)) nearest = i;
            return nearest;
        }

        private void Follow()
        {
            int at = Nearest(Offset);
            if (_dragging) _target = at;

            if (previous && previous.Locked != at <= 0)          previous.Locked = at <= 0;
            if (next && next.Locked != at >= Count - 1)          next.Locked     = at >= Count - 1;

            if (at == _index) return;
            _index = at;
            Changed?.Invoke(at);
        }

        private void StopSnap()
        {
            if (_snap != null) StopCoroutine(_snap);
            _snap = null;
        }
    }
}
