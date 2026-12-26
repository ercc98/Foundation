using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ErccDev.Foundation.UI.Screens
{
    /// <summary>Tells when the finger leaves a slider: Slider has no event for it. Added at runtime, next to it.</summary>
    [AddComponentMenu("")]
    internal sealed class SliderRelease : MonoBehaviour, IPointerUpHandler
    {
        public Action released;

        public void OnPointerUp(PointerEventData eventData) => released?.Invoke();
    }
}
