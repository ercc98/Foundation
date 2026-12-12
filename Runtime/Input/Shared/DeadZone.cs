using UnityEngine;

namespace ErccDev.Foundation.Input.Shared
{
    internal static class DeadZone
    {
        /// <summary>Radial dead zone: zero inside it, then rescaled so the output ramps from 0 to 1.</summary>
        public static Vector2 Radial(Vector2 raw, float deadZone)
        {
            deadZone = Mathf.Clamp01(deadZone);
            float magnitude = raw.magnitude;

            if (magnitude <= deadZone)
                return Vector2.zero;

            float scaled = Mathf.InverseLerp(deadZone, 1f, magnitude);
            return raw.normalized * Mathf.Clamp01(scaled);
        }
    }
}
