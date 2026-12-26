namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>
    /// Which outline of the style a <see cref="UiShape"/> draws. Not a <see cref="UiShapeRule"/>, which is a measure
    /// applied to a rect. Append only: assets store the index.
    /// </summary>
    public enum UiShapeSlot
    {
        None, Button, Strip, StripPressed, Chip, Badge, Row, Switch, Track, Picture, Mark, MarkBack, Slab, SlabSide, Blade, BladeUnder, Page, PageUnder,
        Sheet, SheetBack, Toast, ModeCard, Place, ModeInfo
    }
}
