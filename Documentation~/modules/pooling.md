# Pooling

Reuses instances of a prefab instead of creating and destroying them. Namespaces: `ErccDev.Foundation.Core.Factories` and `ErccDev.Foundation.Core.Pooling`.

## Use a factory

```csharp
using UnityEngine;
using ErccDev.Foundation.Core.Factories;
using ErccDev.Foundation.Core.Pooling;

public class Bullet : MonoBehaviour, IPoolable
{
    public void OnSpawned()  { /* reset speed, trail, hits... */ }
    public void OnRecycled() { /* stop effects */ }
}
```

```csharp
public class BulletFactory : Factory<Bullet> { }
```

Keep each `MonoBehaviour` in its own file. Add the factory to the scene, assign the prefab and the initial size, and then:

```csharp
Bullet bullet = factory.Spawn(position, rotation);
factory.Recycle(bullet);
```

## Good to know

- `IPoolable` is optional and is only searched on the same GameObject as the pooled component, not on its children.
- The pool grows when it runs out and has no maximum size.
- The order in which instances are reused is not guaranteed.
- Create the instances from an inactive prefab if `OnEnable` should not run while the pool fills up.
- `ObjectPool<T>` can be used without a factory. Its instances come back inactive, so activate them yourself.

## Known issue in 2.0.1

**Recycle each instance once.** Recycling it twice puts it in the pool twice, and two later spawns return the same object. This happens easily when a timer and a collision both recycle a bullet. Guard it:

```csharp
if (bullet.gameObject.activeSelf) factory.Recycle(bullet);
```
