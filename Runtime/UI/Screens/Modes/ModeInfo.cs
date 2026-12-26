using UnityEngine;

namespace ErccDev.Foundation.UI.Screens
{
    public enum ModeState { Open, Purchasable, Locked }

    /// <summary>One mode of a <see cref="ModeScreen"/>. The game decides its state; a cost of 0 shows no price.</summary>
    public struct ModeInfo
    {
        public string id, title, text, how;
        public Sprite art;
        public ModeState state;
        public int cost;
    }
}
