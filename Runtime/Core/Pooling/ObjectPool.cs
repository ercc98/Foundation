using UnityEngine;

namespace ErccDev.Foundation.Core.Pooling
{
    /// <summary>
    /// Component pool backed by UnityEngine.Pool.ObjectPool. Instances are created inactive under
    /// <c>parent</c>, pre-warmed to <c>initialSize</c>, never capped, and deactivated on Release.
    /// Reuse order is up to UnityEngine.Pool and not guaranteed.
    /// </summary>
    public class ObjectPool<T> : IObjectPool<T> where T : Component
    {
        private readonly UnityEngine.Pool.ObjectPool<T> _pool;

        public ObjectPool(T prefab, int initialSize, Transform parent = null)
        {
            _pool = new UnityEngine.Pool.ObjectPool<T>(
                createFunc:       () => { var obj = Object.Instantiate(prefab, parent); obj.gameObject.SetActive(false); return obj; },
                actionOnRelease:  obj => obj.gameObject.SetActive(false),
                collectionCheck:  false,                          // double Release stays tolerated, as before
                defaultCapacity:  Mathf.Max(1, initialSize),
                maxSize:          int.MaxValue);

            var warm = new T[Mathf.Max(0, initialSize)];
            for (int i = 0; i < warm.Length; i++) warm[i] = _pool.Get();
            foreach (var obj in warm) _pool.Release(obj);
        }

        /// <summary>
        /// Rent an object from the pool (or create a new one if empty).
        /// </summary>
        public T Get() => _pool.Get();

        /// <summary>
        /// Return an object back to the pool.
        /// </summary>
        public void Release(T obj) => _pool.Release(obj);
    }
}
