using System;
using System.Collections.Generic;
using ErccDev.Foundation.Input.Devices;
using ErccDev.Foundation.Input.Gamepad;
using UnityEngine;

namespace ErccDev.Foundation.Input.UGUI
{
    /// <summary>
    /// On-screen controls and a real pad behind one pair of gamepad contracts: the larger stick wins, and a button
    /// is pressed while either source holds it. <see cref="IsConnected"/> still means a real pad.
    /// </summary>
    [AddComponentMenu("ErccDev/Input/Touch Gamepad Input")]
    public class TouchGamepadInput : MonoBehaviour, IGamepadSticksInput, IGamepadButtonsInput
    {
        [Serializable]
        public class ButtonBinding
        {
            public TouchButton   button;
            public GamepadButton role;
        }

        [SerializeField] VirtualJoystick move;
        [SerializeField] VirtualJoystick look;
        [SerializeField] List<ButtonBinding> buttons = new();
        [Tooltip("Empty = the one on this object, added if there is none.")]
        [SerializeField] GamepadInputSystem gamepad;

        public event Action<Vector2> MoveChanged;
        public event Action<Vector2> LookChanged;
        public event Action<GamepadButton> ButtonPressed;
        public event Action<GamepadButton> ButtonReleased;

        public Vector2 Move => _move;
        public Vector2 Look => _look;

        public bool IsConnected => ActiveInputDevice.HasPad();

        public bool IsPressed(GamepadButton button) => _held.Contains(button);

        Vector2 _move;
        Vector2 _look;

        readonly HashSet<GamepadButton> _held = new();
        readonly List<Action> _teardown = new();

        // ---------- Lifecycle ----------

        protected virtual void Awake()
        {
            if (gamepad == null && !TryGetComponent(out gamepad))
                gamepad = gameObject.AddComponent<GamepadInputSystem>();
        }

        protected virtual void OnEnable()
        {
            Listen(move);
            Listen(look);

            foreach (var binding in buttons)
                Listen(binding);

            if (gamepad != null)
            {
                gamepad.MoveChanged    += OnStick;
                gamepad.LookChanged    += OnStick;
                gamepad.ButtonPressed  += Evaluate;
                gamepad.ButtonReleased += Evaluate;
                _teardown.Add(() =>
                {
                    gamepad.MoveChanged    -= OnStick;
                    gamepad.LookChanged    -= OnStick;
                    gamepad.ButtonPressed  -= Evaluate;
                    gamepad.ButtonReleased -= Evaluate;
                });
            }

            // What is already held raises no new event, so read it.
            OnStick(default);

            for (var role = GamepadButton.South; role <= GamepadButton.Select; role++)
                Evaluate(role);
        }

        protected virtual void OnDisable()
        {
            foreach (var undo in _teardown) undo();
            _teardown.Clear();

            SetMove(Vector2.zero);
            SetLook(Vector2.zero);

            for (var role = GamepadButton.South; role <= GamepadButton.Select; role++)
                SetHeld(role, false);
        }

        // ---------- Sources ----------

        void Listen(VirtualJoystick joystick)
        {
            if (joystick == null) return;

            joystick.ValueChanged += OnStick;
            _teardown.Add(() => joystick.ValueChanged -= OnStick);
        }

        void Listen(ButtonBinding binding)
        {
            if (binding == null || binding.button == null) return;

            var button = binding.button;
            var role   = binding.role;

            Action changed = () => Evaluate(role);
            button.Pressed  += changed;
            button.Released += changed;
            _teardown.Add(() => { button.Pressed -= changed; button.Released -= changed; });
        }

        void OnStick(Vector2 _)
        {
            SetMove(Larger(move, gamepad != null ? gamepad.Move : Vector2.zero));
            SetLook(Larger(look, gamepad != null ? gamepad.Look : Vector2.zero));
        }

        static Vector2 Larger(VirtualJoystick joystick, Vector2 pad)
        {
            Vector2 touch = joystick != null ? joystick.Value : Vector2.zero;
            return touch.sqrMagnitude > pad.sqrMagnitude ? touch : pad;
        }

        void Evaluate(GamepadButton role)
        {
            bool held = gamepad != null && gamepad.IsPressed(role);

            foreach (var binding in buttons)
                held |= binding != null && binding.role == role && binding.button != null && binding.button.IsPressed;

            SetHeld(role, held);
        }

        // ---------- State ----------

        void SetMove(Vector2 value)
        {
            if (_move == value) return;
            _move = value;
            MoveChanged?.Invoke(value);
        }

        void SetLook(Vector2 value)
        {
            if (_look == value) return;
            _look = value;
            LookChanged?.Invoke(value);
        }

        void SetHeld(GamepadButton role, bool held)
        {
            if (held)
            {
                if (_held.Add(role)) ButtonPressed?.Invoke(role);
            }
            else if (_held.Remove(role))
            {
                ButtonReleased?.Invoke(role);
            }
        }
    }
}
