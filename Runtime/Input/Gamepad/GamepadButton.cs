namespace ErccDev.Foundation.Input.Gamepad
{
    /// <summary>
    /// Digital buttons, named by physical position/role so the contract stays controller-agnostic.
    /// South/East/West/North map to A/B/X/Y on Xbox and Cross/Circle/Square/Triangle on PlayStation.
    /// Start/Select are the menu buttons (Menu/View on Xbox, Options/Share on PlayStation).
    /// </summary>
    public enum GamepadButton
    {
        South,
        East,
        West,
        North,
        LeftShoulder,
        RightShoulder,
        Start,
        Select,
    }
}
