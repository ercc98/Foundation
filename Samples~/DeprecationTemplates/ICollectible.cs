using UnityEngine;

namespace ErccDev.Foundation.Samples.Templates
{
    /// <summary>Template: something a collector can pick up. Copy it into your game and adapt it.</summary>
    public interface ICollectible
    {
        int Value { get; }
        bool TryCollect(GameObject collector);
    }
}
