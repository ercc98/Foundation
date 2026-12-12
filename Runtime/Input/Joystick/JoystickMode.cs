namespace ErccDev.Foundation.Input.Joystick
{
    public enum JoystickMode
    {
        Fixed,      // stays where it was placed
        Floating,   // recenters where the finger lands
        Dynamic,    // floating, and follows the finger past the radius
    }
}
