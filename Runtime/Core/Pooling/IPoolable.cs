namespace ErccDev.Foundation.Core.Pooling
{
    /// <summary>
    /// Optional hook for pooled components: Factory calls <see cref="OnSpawned"/> right after the
    /// instance is positioned and activated, and <see cref="OnRecycled"/> right before it returns to the pool.
    /// Only the instance's own components are checked (not children). Use it to reset state instead of relying on OnEnable/OnDisable.
    /// </summary>
    public interface IPoolable
    {
        void OnSpawned();
        void OnRecycled();
    }
}
