using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>The shapes of a look: its family, sprites, lip depth and tilts (degrees, positive is counterclockwise).</summary>
    [CreateAssetMenu(fileName = "UiStyle", menuName = "ErccDev/UI/Style")]
    public class UiStyle : ScriptableObject
    {
        public UiFamily family;
        public Sprite button, panel, sheet, box, chip, tab;
        public float lip, sheetTilt, tabTilt, cardTilt;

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
