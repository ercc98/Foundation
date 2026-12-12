using ErccDev.Foundation.Input.Shared;
using UnityEngine;

namespace ErccDev.Foundation.Input.Joystick
{
    /// <summary>Joystick math without UI: turns an offset from the center into the handle position and the value.</summary>
    internal static class JoystickShaping
    {
        /// <summary>Where the handle is drawn, -1..1: the offset clamped to the radius.</summary>
        public static Vector2 Handle(Vector2 offset, float radius)
            => Vector2.ClampMagnitude(offset / Mathf.Max(radius, 0.001f), 1f);

        /// <summary>Reported value, -1..1: the handle with the dead zone and the optional 8-direction snap applied.</summary>
        public static Vector2 Value(Vector2 handle, float deadZone, bool snapToEightDirections)
        {
            Vector2 value = DeadZone.Radial(handle, deadZone);
            return snapToEightDirections ? SnapToEight(value) : value;
        }

        /// <summary>The offset without the axis the joystick does not use.</summary>
        public static Vector2 OnAxes(Vector2 offset, JoystickAxes axes) => axes switch
        {
            JoystickAxes.Horizontal => new Vector2(offset.x, 0f),
            JoystickAxes.Vertical   => new Vector2(0f, offset.y),
            _                       => offset
        };

        static Vector2 SnapToEight(Vector2 value)
        {
            if (value == Vector2.zero) return value;

            int step = Mathf.RoundToInt(Mathf.Atan2(value.y, value.x) / (Mathf.PI * 0.25f));
            var direction = (step & 7) switch
            {
                0 => Vector2.right,
                1 => new Vector2(1f, 1f),
                2 => Vector2.up,
                3 => new Vector2(-1f, 1f),
                4 => Vector2.left,
                5 => new Vector2(-1f, -1f),
                6 => Vector2.down,
                _ => new Vector2(1f, -1f)
            };
            return direction.normalized * value.magnitude;
        }
    }
}
