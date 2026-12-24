using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Pad = UnityEngine.InputSystem.Gamepad;

namespace ErccDev.Foundation.Input.Devices
{
    /// <summary>
    /// What the player is using right now. A pressed button, or a stick or trigger past 0.3, on a pad switches to
    /// Gamepad; a touch (in the Editor also a mouse click) or losing the last pad switches back. Connecting a pad
    /// changes nothing, and on-screen virtual pads are ignored. Listens from the first read or subscriber.
    /// </summary>
    public static class ActiveInputDevice
    {
        const float  AnalogThreshold = 0.3f;
        const string OnScreenUsage   = "OnScreen";

        static InputDeviceKind _current;
        static InputSettings   _attachedUnder;   // tells one input system state from another; null = not listening
        static Action<InputDeviceKind> _changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            InputSystem.onAfterUpdate -= Poll;
            _attachedUnder = null;
            _changed       = null;
            _current       = InputDeviceKind.Touch;
        }

        internal static void ResetForTests() => ResetStatics();

        public static InputDeviceKind Current
        {
            get { Attach(); return _current; }
        }

        public static event Action<InputDeviceKind> Changed
        {
            add    { Attach(); _changed += value; }
            remove { _changed -= value; }
        }

        static void Attach()
        {
            if (_attachedUnder != null && _attachedUnder == InputSystem.settings) return;

            _attachedUnder = InputSystem.settings;
            _current       = Initial();

            InputSystem.onAfterUpdate -= Poll;
            InputSystem.onAfterUpdate += Poll;
        }

        static InputDeviceKind Initial()
        {
            bool pad = HasPad();

            if (Application.isMobilePlatform || (Touchscreen.current != null && !pad)) return InputDeviceKind.Touch;

            return pad ? InputDeviceKind.Gamepad : InputDeviceKind.Touch;
        }

        // ---------- Polling ----------

        static void Poll()
        {
            var update = InputState.currentUpdateType;
            if (update == InputUpdateType.Editor || update == InputUpdateType.BeforeRender) return;

            var  screen  = Touchscreen.current;
            bool touched = screen != null && NewFinger(screen);
            bool held    = screen != null && screen.press.isPressed;

            if (Application.isEditor && Mouse.current != null)
            {
                touched |= Mouse.current.leftButton.wasPressedThisFrame;
                held    |= Mouse.current.leftButton.isPressed;
            }

            if (touched) { Set(InputDeviceKind.Touch); return; }

            bool hasPad = false;
            var  pads   = Pad.all;

            for (int i = 0; i < pads.Count; i++)
            {
                if (IsOnScreen(pads[i])) continue;

                hasPad = true;

                // A resting finger does not stop a button; a stick left tilted does not take over from the finger.
                if (AnyButtonDown(pads[i]) || (!held && AnyAnalog(pads[i])))
                {
                    Set(InputDeviceKind.Gamepad);
                    return;
                }
            }

            if (!hasPad) Set(InputDeviceKind.Touch);
        }

        // Every finger counts: the primary press stays down until all of them lift.
        static bool NewFinger(Touchscreen screen)
        {
            var touches = screen.touches;

            for (int i = 0; i < touches.Count; i++)
                if (touches[i].press.wasPressedThisFrame) return true;

            return false;
        }

        static void Set(InputDeviceKind kind)
        {
            if (_current == kind) return;

            _current = kind;
            _changed?.Invoke(kind);
        }

        /// <summary>True when a physical pad is connected; on-screen virtual pads do not count.</summary>
        internal static bool HasPad()
        {
            var pads = Pad.all;

            for (int i = 0; i < pads.Count; i++)
                if (!IsOnScreen(pads[i])) return true;

            return false;
        }

        static bool IsOnScreen(InputDevice device)
        {
            var usages = device.usages;

            for (int i = 0; i < usages.Count; i++)
                if (usages[i] == OnScreenUsage) return true;

            return false;
        }

        static bool AnyButtonDown(Pad pad)
            => pad.buttonSouth.wasPressedThisFrame     || pad.buttonEast.wasPressedThisFrame
            || pad.buttonWest.wasPressedThisFrame      || pad.buttonNorth.wasPressedThisFrame
            || pad.leftShoulder.wasPressedThisFrame    || pad.rightShoulder.wasPressedThisFrame
            || pad.startButton.wasPressedThisFrame     || pad.selectButton.wasPressedThisFrame
            || pad.leftStickButton.wasPressedThisFrame || pad.rightStickButton.wasPressedThisFrame
            || pad.dpad.up.wasPressedThisFrame         || pad.dpad.down.wasPressedThisFrame
            || pad.dpad.left.wasPressedThisFrame       || pad.dpad.right.wasPressedThisFrame;

        static bool AnyAnalog(Pad pad)
            => pad.leftStick.ReadValue().sqrMagnitude  > AnalogThreshold * AnalogThreshold
            || pad.rightStick.ReadValue().sqrMagnitude > AnalogThreshold * AnalogThreshold
            || pad.leftTrigger.ReadValue()  > AnalogThreshold
            || pad.rightTrigger.ReadValue() > AnalogThreshold;
    }
}
