# Services and rewards

## Service context

`IServiceContext` gives conditions and rewards access to your systems. Namespace: `ErccDev.Foundation.Core.Services`. Assembly: `ErccDev.Foundation.Shared`, which your asmdef must reference.

```csharp
var context = new GameContext()
    .Add<IWallet>(wallet)
    .Add<IInventory>(inventory);
```

- `TryGet<T>` and `Get<T>` search by the **declared** type. Something added as `IWallet` is not found as `Wallet`.
- `Get<T>` returns `null` when the service is missing.
- One context can serve achievements, collection, rewards and tutorials.

Achievements and collection take the context from an inspector slot, which needs a `MonoBehaviour`. Copy the adapter in [Getting started](../getting-started.md#4-connect-your-game-to-conditions-and-rewards).

## Rewards

A reward is an asset that knows how to grant something. Namespace: `ErccDev.Foundation.Core.Rewards`.

```csharp
using UnityEngine;
using ErccDev.Foundation.Core.Rewards;
using ErccDev.Foundation.Core.Services;

[CreateAssetMenu(menuName = "My Game/Rewards/Coins")]
public class CoinReward : Reward
{
    [SerializeField, Min(1)] private int amount = 50;

    public override void Grant(IServiceContext context)
    {
        if (context != null && context.TryGet<IWallet>(out var wallet)) wallet.Add(amount);
    }
}
```

The same reward assets work in achievements and in collection entries.

`Grant` receives `null` when no context provider is assigned, so check it.
