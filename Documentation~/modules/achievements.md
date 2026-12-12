# Achievements

Tracks conditions, unlocks achievements, grants rewards and saves the progress. Namespace: `ErccDev.Foundation.Core.Achievements`.

[Getting started](../getting-started.md#5-add-an-achievement) has the step-by-step setup.

## Parts

| Type | Role |
|---|---|
| `AchievementDefinition` | Asset with the id, texts, icon, condition and rewards |
| `AchievementCondition` | Asset that decides when it unlocks |
| `AchievementManagerBase` | Scene component. Use it directly or subclass it |
| `AchievementNotificationSource` | Optional: shows a toast on unlock |

## When conditions are checked

- **`autoEvaluate` on:** the manager checks when a condition reports progress. This works for conditions that implement `IProgressNotifier`, such as `EventCountCondition`.
- **`autoEvaluate` off (default):** call `Evaluate()` when something relevant happens. Do not call it every frame.

## Write a condition

```csharp
using UnityEngine;
using ErccDev.Foundation.Core.Achievements;
using ErccDev.Foundation.Core.Services;

public interface IPlayerLevel { int Level { get; } }

[CreateAssetMenu(menuName = "My Game/Conditions/Reach Level")]
public class ReachLevelCondition : AchievementCondition
{
    [Min(1)] public int level = 10;
    private IPlayerLevel _player;

    public override void  Initialize(IServiceContext context) => context?.TryGet(out _player);
    public override bool  IsCompleted() => _player != null && _player.Level >= level;
    public override float Progress01    => _player != null ? Mathf.Clamp01(_player.Level / (float)level) : 0f;
    public override void  Cleanup()     => _player = null;
}
```

Implement `IPersistentCondition` if the condition counts something that must survive between sessions.

## Show them in your UI

`IAchievementService` has what a list needs: `IsUnlocked(id)`, `GetProgress01(id)` and `OnUnlocked`.

## Saving

Unlocks save immediately. Partial progress saves at most every `saveInterval` seconds, and also on pause, focus loss and destroy. The file is `saveFileName`.

## Limits

- Do not change an `achievementId` after release: the unlock is stored under it.
- Ids must be unique and not empty. The validator finds duplicates but not empty ids.
- Give each achievement its own condition asset. Conditions keep their progress in the asset, so sharing one mixes the results.
- `CollectionCompletionCondition` does not trigger `autoEvaluate`. See [Collection](collection.md#achievements-based-on-the-collection).
