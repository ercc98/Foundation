using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Core.Factories;
using ErccDev.Foundation.Core.Pooling;

public class FactoryPoolableTests
{
    private class PoolableComponent : MonoBehaviour, IPoolable
    {
        public int Spawned, Recycled;
        public bool ActiveWhenSpawned, ActiveWhenRecycled;

        public void OnSpawned()  { Spawned++;  ActiveWhenSpawned  = gameObject.activeSelf; }
        public void OnRecycled() { Recycled++; ActiveWhenRecycled = gameObject.activeSelf; }
    }

    private class PlainComponent : MonoBehaviour { }

    private class PoolableFactory : Factory<PoolableComponent> { }
    private class PlainFactory    : Factory<PlainComponent>    { }

    private GameObject _root, _prefabGo;

    [TearDown]
    public void TearDown()
    {
        if (_root)     Object.DestroyImmediate(_root);
        if (_prefabGo) Object.DestroyImmediate(_prefabGo);
    }

    [Test]
    public void Spawn_And_Recycle_Call_IPoolable_Hooks()
    {
        _root     = new GameObject("Factory");
        _prefabGo = new GameObject("Prefab", typeof(PoolableComponent));
        var factory = _root.AddComponent<PoolableFactory>();
        factory.prefab = _prefabGo.GetComponent<PoolableComponent>();

        var instance = factory.Spawn(Vector3.zero, Quaternion.identity);
        Assert.AreEqual(1, instance.Spawned);
        Assert.IsTrue(instance.ActiveWhenSpawned, "OnSpawned must run after the instance is activated.");
        Assert.AreEqual(0, instance.Recycled);

        factory.Recycle(instance);
        Assert.AreEqual(1, instance.Recycled);
        Assert.IsTrue(instance.ActiveWhenRecycled, "OnRecycled must run before the pool deactivates the instance.");
        Assert.IsFalse(instance.gameObject.activeSelf);
    }

    [Test]
    public void Double_Recycle_Calls_OnRecycled_Once()
    {
        _root     = new GameObject("Factory");
        _prefabGo = new GameObject("Prefab", typeof(PoolableComponent));
        var factory = _root.AddComponent<PoolableFactory>();
        factory.prefab = _prefabGo.GetComponent<PoolableComponent>();
        var instance = factory.Spawn(Vector3.zero, Quaternion.identity);

        factory.Recycle(instance);
        factory.Recycle(instance);

        Assert.AreEqual(1, instance.Recycled);
    }

    [Test]
    public void Components_Without_IPoolable_Spawn_And_Recycle_As_Before()
    {
        _root     = new GameObject("Factory");
        _prefabGo = new GameObject("Prefab", typeof(PlainComponent));
        var factory = _root.AddComponent<PlainFactory>();
        factory.prefab = _prefabGo.GetComponent<PlainComponent>();

        var instance = factory.Spawn(Vector3.zero, Quaternion.identity);
        Assert.IsTrue(instance.gameObject.activeSelf);

        Assert.DoesNotThrow(() => factory.Recycle(instance));
        Assert.IsFalse(instance.gameObject.activeSelf);
    }
}
