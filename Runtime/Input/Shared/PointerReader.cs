using UnityEngine;
using UnityEngine.InputSystem;

namespace ErccDev.Foundation.Input.Shared
{
    internal static class PointerReader
    {
        /// <summary>
        /// Reads the position from the pointer that raised the press. The position action may not have
        /// processed the same event yet, so its value can be stale (origin on the first touch, the
        /// previous lift point after that). Falls back to the position action for non-pointer devices.
        /// </summary>
        public static Vector2 ReadPressPosition(InputAction.CallbackContext ctx, InputActionReference fallback)
        {
            if (ctx.control?.device is Pointer pointer)
                return pointer.position.ReadValue();

            return Read(fallback);
        }

        /// <summary>Current value of a position action; zero when it is not assigned.</summary>
        public static Vector2 Read(InputActionReference position)
            => position != null && position.action != null ? position.action.ReadValue<Vector2>() : Vector2.zero;
    }
}
