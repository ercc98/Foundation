# Collection

An album of unique entries that the player discovers once and keeps. Namespace: `ErccDev.Foundation.Core.Collection`.

## Set up

1. Create one **ErccDev > Collection > Entry** per item, each with a unique `entryId`.
2. Create an **ErccDev > Collection > Catalog** and add the entries.
3. Create an **ErccDev > Collection > Collection Progress Data**.
4. Add a `CollectionManagerBase` to the scene and assign the catalog and the progress.

```csharp
bool isNew = collection.Discover("red_apple");   // false if already discovered or not in the catalog
```

## Show it in your UI

Read entries from the catalog (`Entries`, `Get`, `TryGet`) and state from `ICollectionService` (`IsDiscovered`, `DiscoveredCount`, `TotalCount`, `Completion01`, `OnDiscovered`).

With Unity UI there is a ready screen: the `Collection` prefab (**GameObject > ErccDev > UI**). Call `CollectionScreen.Bind(catalog, service, provider)`. It makes one card per entry; an `ICollectionCardProvider` sets the texts, progress and owned state when the entry's own are not enough.

## Optional components

| Component | What it adds |
|---|---|
| `CollectionRewardGranter` | Grants the rewards of an entry on its first discovery |
| `CollectionNotificationSource` | Shows a toast for discoveries and for completing the album |
| `UnlockCollectionEntryReward` (asset) | Lets a reward discover an entry |
| `CollectionCompletionCondition` (asset) | Lets an achievement require part of the album, or all of it |

## Keep the progress asset clean

The progress lives in a ScriptableObject, so entries you discover in Play Mode stay in the asset. Without a fix, a build can give new players your test progress.

Work on a runtime copy:

```csharp
using UnityEngine;
using ErccDev.Foundation.Core.Collection;

public class GameCollection : CollectionManagerBase
{
    protected override void LoadProgress()
    {
        if (progress != null) progress = Instantiate(progress);   // Play Mode no longer edits the asset
        base.LoadProgress();
    }
}
```

Make sure the asset's list is empty once. From then on it stays empty.

With this class, read progress through the manager. Other references to the asset will not see the copy.

## Achievements based on the collection

`CollectionCompletionCondition` finds the collection through the [service context](services-and-rewards.md), so register it there as `ICollectionService`.

It does not report its own progress, so evaluate when an entry is discovered:

```csharp
using UnityEngine;
using ErccDev.Foundation.Core.Achievements;
using ErccDev.Foundation.Core.Collection;

public class EvaluateOnDiscovery : MonoBehaviour
{
    [SerializeField] private CollectionManagerBase  collection;
    [SerializeField] private AchievementManagerBase achievements;

    private void OnEnable()  => collection.OnDiscovered += Evaluate;
    private void OnDisable() => collection.OnDiscovered -= Evaluate;

    private void Evaluate(CollectionEntryDefinition _) => achievements.Evaluate();
}
```

## Limits

- Do not change an `entryId` after release: discoveries are stored under it.
- If you remove an entry from the catalog, players who discovered it still have it counted, so the album can look complete too early.
