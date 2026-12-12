using UnityEngine;

namespace ErccDev.Foundation.Input.UI
{
    /// <summary>Tells whether a screen position is covered by UI, so a touch that starts there can be ignored.</summary>
    public interface IPointerUIFilter
    {
        bool IsOverUI(Vector2 screenPosition);
    }
}
