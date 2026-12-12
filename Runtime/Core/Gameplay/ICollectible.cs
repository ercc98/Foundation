using UnityEngine;

namespace ErccDev.Foundation.Core.Gameplay
{
    [System.Obsolete("Declare your own collectible contract; a template ships in the \"Deprecation Templates\" sample. Will be removed in 2.0.")]
    public interface ICollectible
    {
        int Value { get; }
        bool TryCollect(GameObject collector);
    }
}