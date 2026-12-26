namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>A colour by the role it plays. Append only: assets store the index.</summary>
    public enum UiColorToken
    {
        Surface, SurfaceAlt, Ink, InkSoft, Sheet, Tab, TabEdge, TabInk, Chip, ChipInk, Scrim, Track, Owned, Pad, PadOpen,
        Reward, RewardInk, Glow, Active, ActiveInk, Focus, Advance, AdvanceEdge, AdvanceInk, Secondary, SecondaryEdge, SecondaryInk,
        Leave, LeaveEdge, LeaveInk, Disabled, DisabledEdge, DisabledInk, Dot, DotOn, DotRing,
        Slab, SlabAlt, SlabInk, SlabSoft, Accent, AccentLight, Backdrop, Best, BestInk, MarkOff
    }

    /// <summary>Which of the style's sprites a graphic shows.</summary>
    public enum UiSpriteSlot { None, Button, Panel, Sheet, Box, Chip, Tab }

    public enum UiFontRole { Display, Body }

    /// <summary>Which prefabs a style goes with. Append only.</summary>
    public enum UiFamily { Raised, Slash, Arc }
}
