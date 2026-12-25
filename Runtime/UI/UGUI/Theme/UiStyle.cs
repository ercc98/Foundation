using System;
using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>The shapes of a look: its family, sprites, cut shapes, lip depth, tilts (degrees, positive is counterclockwise) and panel measures.</summary>
    [CreateAssetMenu(fileName = "UiStyle", menuName = "ErccDev/UI/Style")]
    public class UiStyle : ScriptableObject
    {
        public UiFamily family;
        public Sprite button, panel, sheet, box, chip, tab;
        public float lip, sheetTilt, tabTilt, cardTilt;
        /// <summary>How far a panel's backing sheet shows on each side, and how much of the title covers the body.</summary>
        public float sheetBorder = 5f, titleOverlap = 27f;
        /// <summary>The outlines a <see cref="UiShape"/> draws, for the families made of cut shapes.</summary>
        public UiShapeEntry[] shapes = Array.Empty<UiShapeEntry>();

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

        /// <summary>The outline of a slot, for a landscape canvas or any other; false when the style has none.</summary>
        public bool TryGetShape(UiShapeSlot slot, bool landscape, out UiShapeDef def)
        {
            foreach (var entry in shapes)
            {
                if (entry.slot != slot) continue;
                def = landscape && entry.hasLandscape ? entry.landscape : entry.shape;
                return def != null;
            }

            def = null;
            return false;
        }
    }
}
