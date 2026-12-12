using UnityEngine;

namespace ErccDev.Foundation.Input.Joystick
{
    [CreateAssetMenu(menuName = "ErccDev/Input/Virtual Joystick Config")]
    public class VirtualJoystickConfig : ScriptableObject
    {
        [Tooltip("Reach of the handle (DPI-scaled screen pixels). At this distance the value is 1.")]
        [Min(1f)] public float radiusPixels = 100f;

        [Tooltip("Radial dead zone. Magnitudes below this read as zero.")]
        [Range(0f, 1f)] public float deadZone = 0.1f;

        [Tooltip("Fixed: stays put. Floating: recenters where the finger lands. Dynamic: also follows the finger past the radius.")]
        public JoystickMode mode = JoystickMode.Fixed;

        public JoystickAxes axes = JoystickAxes.Both;

        [Tooltip("Round the direction to the nearest 45 degrees. The magnitude stays analog.")]
        public bool snapToEightDirections = false;
    }
}
