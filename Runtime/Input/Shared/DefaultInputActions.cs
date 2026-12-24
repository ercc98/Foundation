using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ErccDev.Foundation.Input.Shared
{
    /// <summary>
    /// The actions behind every default config: one in-memory asset with a Pointer and a Gamepad map, shared by
    /// all modules (<see cref="InputActionLease"/> counts who keeps each one enabled). Built on first use.
    /// </summary>
    internal static class DefaultInputActions
    {
        static InputActionAsset _asset;
        static InputSettings    _builtUnder;   // tells one input system state from another
        static readonly Dictionary<string, InputActionReference> _references = new();

        // Keeps a previous play session's actions out when domain reload is disabled.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _asset      = null;
            _builtUnder = null;
            _references.Clear();
        }

        internal static void ResetForTests() => ResetStatics();

        public static InputActionReference PointerPress    => Get("Pointer/press");
        public static InputActionReference PointerPosition => Get("Pointer/position");

        /// <summary>An action of the Gamepad map, named after the field of GamepadInputConfig it fills.</summary>
        public static InputActionReference Gamepad(string field) => Get("Gamepad/" + field);

        static InputActionReference Get(string path)
        {
            // An input system reset (InputTestFixture in a game's tests) leaves the old asset's action state stale.
            // The old asset is only dropped, never destroyed: a live config may still point at it.
            if (_asset == null || _builtUnder != InputSystem.settings)
            {
                _references.Clear();
                _asset      = Build();
                _builtUnder = InputSystem.settings;
            }

            if (!_references.TryGetValue(path, out var reference) || reference == null)
            {
                reference           = InputActionReference.Create(_asset.FindAction(path, throwIfNotFound: true));
                reference.hideFlags = HideFlags.HideAndDontSave;
                _references[path]   = reference;
            }

            return reference;
        }

        static InputActionAsset Build()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name      = "ErccDevDefaultInputActions";
            asset.hideFlags = HideFlags.HideAndDontSave;

            var pointer = asset.AddActionMap("Pointer");
            Button(pointer, "press", "<Pointer>/press");
            Value(pointer, "position", "<Pointer>/position", "Vector2");

            var pad = asset.AddActionMap("Gamepad");
            Value(pad, "moveAction", "<Gamepad>/leftStick", "Vector2");
            Value(pad, "lookAction", "<Gamepad>/rightStick", "Vector2");
            Button(pad, "buttonSouth",   "<Gamepad>/buttonSouth");
            Button(pad, "buttonEast",    "<Gamepad>/buttonEast");
            Button(pad, "buttonWest",    "<Gamepad>/buttonWest");
            Button(pad, "buttonNorth",   "<Gamepad>/buttonNorth");
            Button(pad, "leftShoulder",  "<Gamepad>/leftShoulder");
            Button(pad, "rightShoulder", "<Gamepad>/rightShoulder");
            Button(pad, "startButton",   "<Gamepad>/start");
            Button(pad, "selectButton",  "<Gamepad>/select");
            Value(pad, "leftTrigger",  "<Gamepad>/leftTrigger",  "Axis");
            Value(pad, "rightTrigger", "<Gamepad>/rightTrigger", "Axis");
            Value(pad, "dpad", "<Gamepad>/dpad", "Vector2");

            return asset;
        }

        static void Button(InputActionMap map, string name, string binding)
            => map.AddAction(name, InputActionType.Button, binding);

        static void Value(InputActionMap map, string name, string binding, string layout)
            => map.AddAction(name, InputActionType.Value, binding, expectedControlLayout: layout);
    }
}
