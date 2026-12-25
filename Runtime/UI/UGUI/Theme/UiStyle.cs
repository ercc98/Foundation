using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>The shapes of a look: its family, sprites, lip depth, tilts (degrees, positive is counterclockwise) and panel measures.</summary>
    [CreateAssetMenu(fileName = "UiStyle", menuName = "ErccDev/UI/Style")]
    public class UiStyle : ScriptableObject
    {
        public UiFamily family;
        public Sprite button, panel, sheet, box, chip, tab;
        public float lip, sheetTilt, tabTilt, cardTilt;
        /// <summary>How far a panel's backing sheet shows on each side, and how much of the title covers the body.</summary>
        public float sheetBorder = 5f, titleOverlap = 27f;

        public Sprite Sprite(UiSpriteSlot slot) => slot switch
        {
            UiSpriteSlot.Button => button,
            UiSpriteSlot.Panel  => panel,
            UiSpriteSlot.Sheet  => sheet,
            UiSpriteSlot.Box    => box,
            UiSpriteSlot.Chip   => chip,
            UiSpriteSlot.Tab    => tab,
            _                   => null
        };
    }
}
