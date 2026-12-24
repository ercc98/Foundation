# Events

A global event channel identified by name. Namespace: `ErccDev.Foundation.Core.Events`. Assembly: `ErccDev.Foundation.Shared`, which your asmdef must reference.

```csharp
using System.Collections.Generic;
using UnityEngine;
using ErccDev.Foundation.Core.Events;

public class CoinCounter : MonoBehaviour
{
    public const string CoinsAdded = "coinsAdded";
    private int _coins;

    private void OnEnable()  => EventBus.StartListening(CoinsAdded, OnCoins);
    private void OnDisable() => EventBus.StopListening(CoinsAdded, OnCoins);

    private void OnCoins(Dictionary<string, object> payload)
    {
        if (payload != null && payload.TryGetValue("amount", out var value) && value is int amount) _coins += amount;
    }

    public static void Add(int amount) => EventBus.Trigger(CoinsAdded, new() { ["amount"] = amount });
}
```

You do not need to add the bus to the scene. The first listener creates it.

## Events raised by the package

Use the constants in `FoundationEvents`:

| Event | Payload |
|---|---|
| `AchievementUnlocked` | `PayloadId`: achievement id |
| `CollectionEntryDiscovered` | `PayloadId`: entry id |
| `CollectionCompleted` | `PayloadCount`: entries discovered |
| `NotificationShown` | `PayloadTitle`: title |
| `TutorialStarted` | `PayloadId`: tutorial id |
| `TutorialStepStarted` | `PayloadId`: step id |
| `TutorialStepCompleted` | `PayloadId`: step id |
| `TutorialStepSkipped` | `PayloadId`: step id |
| `TutorialEnded` | `PayloadId`: tutorial id, `PayloadSkipped`: `true` when it was skipped (bool) |

## Good to know

- Event names are case-sensitive. Keep yours in constants.
- The payload can be `null`.
- Always pair `StartListening` with `StopListening`; the bus survives scene loads.
- If a listener throws, the error is logged and the rest still run.
- It only works in Play Mode.
- Each payload allocates, so do not use it for per-frame messages.
