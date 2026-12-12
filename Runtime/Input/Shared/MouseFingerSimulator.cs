using ErccDev.Foundation.Input.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ErccDev.Foundation.Input.Shared
{
    /// <summary>
    /// Two fingers from one mouse: while the modifier and the left button are held, one finger is the cursor and
    /// the other its mirror around the point where the button went down. Moving away from that point pinches
    /// out, toward it pinches in, circling it twists.
    /// </summary>
    internal sealed class MouseFingerSimulator
    {
        // The fingers start on the same point: wait for some separation, so the start distance is usable.
        const float MinStartRadius = 10f;

        Vector2 _pivot;
        bool    _buttonDown;
        bool    _ignored;   // the button went down over UI
        bool    _active;

        public void Reset() => _buttonDown = _ignored = _active = false;

        public bool TryGetPair(in TwoFingerSettings settings, out Vector2 a, out Vector2 b)
        {
            a = b = default;

            var mouse = Mouse.current;

            if (!IsAllowed(settings.MouseSimulation) || mouse == null || !mouse.leftButton.isPressed)
            {
                Reset();
                return false;
            }

            Vector2 cursor = mouse.position.ReadValue();

            if (!_buttonDown)
            {
                _buttonDown = true;
                _pivot      = cursor;
                _ignored    = settings.IgnorePressOverUI && PointerUIFilter.IsOverUI(cursor);
            }

            if (_ignored || !IsHeld(settings.SimulationModifier))
            {
                _active = false;
                return false;
            }

            if (!_active && Vector2.Distance(cursor, _pivot) < MinStartRadius)
                return false;

            _active = true;
            a = _pivot * 2f - cursor;
            b = cursor;
            return true;
        }

        static bool IsAllowed(MouseSimulationMode mode) => mode switch
        {
            MouseSimulationMode.Always     => true,
            MouseSimulationMode.EditorOnly => Application.isEditor,
            _                              => false
        };

        static bool IsHeld(Key modifier)
            => modifier != Key.None && Keyboard.current != null && Keyboard.current[modifier].isPressed;
    }
}
