using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>
    /// The screens of a canvas. State changes at once and the animation follows. Keep the screens together under one
    /// parent: the navigator reorders them. Reads Escape (Android's Back) and the gamepad's east button.
    /// </summary>
    [AddComponentMenu("ErccDev/UI/Screen Navigator")]
    public class ScreenNavigator : MonoBehaviour, IScreenNavigator
    {
        [SerializeField] internal UiScreen first;
        [SerializeField] internal bool readsBack = true;
        public UnityEvent onBackAtRoot = new();

        /// <summary>Above zero, no navigator nor carousel reads keys: a curtain holds them, as it holds the touches.</summary>
        internal static int InputHolds;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => InputHolds = 0;

        private readonly List<UiScreen> _stack   = new();
        private readonly List<UiScreen> _removed = new();
        private List<UiScreen> _shown = new();
        private IDisposable _buttons;
        private bool _applying, _dirty, _keys, _keyPressed, _typing;

        public event Action<UiScreen> Changed;

        public UiScreen Current
        {
            get
            {
                for (int i = _stack.Count - 1; i >= 0; i--)
                    if (_stack[i]) return _stack[i];
                return null;
            }
        }

        public int Depth
        {
            get
            {
                int depth = 0;
                foreach (var screen in _stack) if (screen) depth++;
                return depth;
            }
        }

        // ---------- IScreenNavigator ----------

        public void Push(UiScreen screen)
        {
            Sweep();
            if (!screen || screen == Current) return;

            int at = _stack.IndexOf(screen);
            if (at < 0) _stack.Add(screen);
            else Remove(at + 1);
            Apply();
        }

        public bool Back()
        {
            Sweep();
            var top = Current;
            if (!top) return false;
            if (top.OnBack()) return true;

            if (top.BackTarget)
            {
                Push(top.BackTarget);
                return true;
            }

            if (Close(top)) return true;

            onBackAtRoot.Invoke();
            return false;
        }

        /// <summary>Closes the top screen without asking it, as long as something stays or it is an overlay.</summary>
        internal bool Close(UiScreen screen)
        {
            Sweep();
            if (!screen || screen != Current || _stack.Count == 1 && !screen.IsOverlay) return false;

            Remove(_stack.Count - 1);
            Apply();
            return true;
        }

        public void Reset(UiScreen root)
        {
            Sweep();
            if (_stack.Count == 1 && _stack[0] == root) return;

            Remove(0);
            if (root)
            {
                _removed.Remove(root);
                _stack.Add(root);
            }
            Apply();
        }

        // ---------- Unity ----------

        private void OnEnable()
        {
            _buttons = InputSystem.onAnyButtonPress.Call(control =>
            {
                _keys       = control.device is Gamepad || control.device is Keyboard;
                _keyPressed = _keys;
            });
        }

        private void OnDisable()
        {
            _buttons?.Dispose();
            _buttons = null;
        }

        private void Start()
        {
            // Something may have opened a popup before this ran: the first screen still goes under it.
            if (!first || _stack.Exists(screen => screen && !screen.IsOverlay)) return;
            _stack.Insert(0, first);
            Apply();
        }

        private void Update()
        {
            Sweep();

            var events = EventSystem.current;
            if (InputHolds > 0)
            {
                _keyPressed = false;
                if (events && !events.alreadySelecting) events.SetSelectedGameObject(null);
                return;
            }

            if (_keyPressed)
            {
                _keyPressed = false;
                if (events && !events.currentSelectedGameObject) Focus();
            }

            // _typing is last frame's: the field may already have closed on this Escape.
            if (readsBack && BackPressed() && !_typing && !Typing()) Back();
        }

        private void LateUpdate() => _typing = Typing();

        private static bool BackPressed()
            => Keyboard.current?.escapeKey.wasPressedThisFrame == true || Gamepad.current?.buttonEast.wasPressedThisFrame == true;

        private static bool Typing()
        {
            var events = EventSystem.current;
            return events && events.currentSelectedGameObject
                && events.currentSelectedGameObject.TryGetComponent<TMP_InputField>(out var field) && field.isFocused;
        }

        // ---------- State ----------

        // Drops destroyed screens and shows what they were covering.
        private void Sweep()
        {
            if (_stack.RemoveAll(screen => !screen) > 0) Apply();
        }

        private void Remove(int from)
        {
            for (int i = from; i < _stack.Count; i++) _removed.Add(_stack[i]);
            _stack.RemoveRange(from, _stack.Count - from);
        }

        // A screen may navigate from OnShown or OnHidden: that runs as one more pass, not inside this one.
        private void Apply()
        {
            if (_applying)
            {
                _dirty = true;
                return;
            }

            _applying = true;
            try
            {
                do
                {
                    _dirty = false;
                    ShowStack();
                }
                while (_dirty);
            }
            finally { _applying = false; }

            Focus();
            try { Changed?.Invoke(Current); }
            finally { NotifyRemoved(); }   // a popup is answered even when a listener throws
        }

        // Visible: from the top down to the first screen that is not an overlay.
        private void ShowStack()
        {
            var visible = new List<UiScreen>();
            for (int i = _stack.Count - 1; i >= 0; i--)
            {
                if (!_stack[i]) continue;
                visible.Insert(0, _stack[i]);
                if (!_stack[i].IsOverlay) break;
            }

            var leaving = _shown.FindAll(screen => screen && !visible.Contains(screen));
            _shown = visible;

            // Draw order follows the stack, with the leaving ones on top while they fade.
            foreach (var screen in visible) screen.transform.SetAsLastSibling();
            foreach (var screen in leaving) screen.transform.SetAsLastSibling();

            foreach (var screen in leaving) screen.Hide();
            var top = Current;
            foreach (var screen in visible)
            {
                screen.Block(screen != top);
                screen.Show();
            }
        }

        private void NotifyRemoved()
        {
            if (_removed.Count == 0) return;
            var removed = _removed.ToArray();
            _removed.Clear();

            foreach (var screen in removed)
                if (screen && !_stack.Contains(screen)) screen.OnRemoved();
        }

        private void Focus()
        {
            var events = EventSystem.current;
            if (!events || events.alreadySelecting) return;

            var top = Current;
            events.SetSelectedGameObject(_keys && top && top.FirstSelected ? top.FirstSelected.gameObject : null);
        }
    }
}
