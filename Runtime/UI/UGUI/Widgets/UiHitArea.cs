using UnityEngine;
using UnityEngine.UI;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>Catches touches and draws nothing: the touch area does not move with the art.</summary>
    [AddComponentMenu("ErccDev/UI/Hit Area")]
    [RequireComponent(typeof(CanvasRenderer))]
    public class UiHitArea : Graphic
    {
        protected override void OnPopulateMesh(VertexHelper vh) => vh.Clear();
    }
}
