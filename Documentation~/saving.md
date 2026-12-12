# Saving

Everything in the package saves through `SaveService`, a static facade over an `ISaveService`. By default it writes JSON files to `Application.persistentDataPath`.

## Which call to use

| You want to save | Call | Identified by |
|---|---|---|
| A `[Serializable]` class | `SaveObject` / `TryLoadObject` | File name |
| One ScriptableObject | `SaveSO` / `LoadSO` | File name |
| Several ScriptableObjects in one file | `SaveAllSO` / `LoadAllSO`, or `GameDataServiceBase` | File name and a key per object |

For new code prefer plain classes: they keep assets out of your save data.

```csharp
using System;
using UnityEngine;
using ErccDev.Foundation.Core.Save;

[Serializable]
public class RunStats
{
    public int version = 1;
    public int bestScore;
}

public static class RunStatsStore
{
    const string File = "run-stats.json";

    public static RunStats Load() => SaveService.TryLoadObject<RunStats>(File, out var data) && data != null ? data : new RunStats();
    public static void Save(RunStats stats) => SaveService.SaveObject(stats, File);
}
```

The package does not migrate data between versions. Keep a `version` field from the first release so you can do it yourself.

## Keys: how not to lose data

`SaveAllSO` stores each object under `asset name|full type name`. If either part changes, the saved entry no longer matches:

1. The object keeps its current values and a warning is logged.
2. The next save overwrites the file, and the old entry is gone.

So once a build is public, do not rename a saved asset, its class or its namespace.

To be free to rename, give the class a fixed key **before its first release**:

```csharp
using UnityEngine;
using ErccDev.Foundation.Core.Save;

[CreateAssetMenu(menuName = "My Game/Settings")]
public class GameSettings : ScriptableObject, ISaveKeyProvider
{
    public float sensitivity = 1f;

    public string SaveKey => "settings";
}
```

Keys must be unique in the file. If you have several assets of the same class, return a serialized id from each one instead of a constant.

Adding a key to a class that already has saves also changes its identity, to `key:settings`. In that case convert the file first. [MIGRATION.md](../MIGRATION.md) has a method you can adapt.

Objects that share a key are matched by list order, and a warning says so.

## GameDataServiceBase

A component that loads a list of ScriptableObjects on `Awake` and saves them on pause and quit. Keep one per project: it survives scene loads and destroys duplicates.

```csharp
using System.Collections.Generic;
using UnityEngine;
using ErccDev.Foundation.Core.Save;

public class GameDataService : GameDataServiceBase
{
    [SerializeField] private ScriptableObject settings;
    [SerializeField] private ScriptableObject profile;

    protected override List<ScriptableObject> BuildObjects() => new() { settings, profile };
}
```

Call `SaveAll()` at your own checkpoints too. Mobile systems can close the app without a quit event.

## ScriptableObjects and the Editor

Loading writes into the asset itself. In the Editor, changes made during Play Mode stay in the asset, so your test progress can end up in a build as a new player's starting data.

Work on a runtime copy, or reset the assets before you build. [Collection](modules/collection.md) shows how to do it for collection progress.

## Replace the service

Pass any `ISaveService` to `SaveService.SetDefault` before something loads, for example to encrypt files or save to the cloud. If your service is a `MonoBehaviour`, assign it to `FoundationRoot` instead.

The default service accepts a folder, which is enough for save slots:

```csharp
SaveService.SetDefault(new JsonFileSaveService(Path.Combine(Application.persistentDataPath, "slot1")));
```

Managers load once, in `Awake`. Choose the slot before you load the scene that contains them.

## What to expect

- **Interrupted writes:** files are written to a temporary file and then swapped, so a crash does not leave half a file.
- **Unreadable files:** the load is skipped, a warning is logged and a `.bak` copy is kept.
- **Write errors:** a full disk or missing permission throws. Catch it where you save.
- **Performance:** saving is synchronous. Do not save every frame.
- **Files from before 1.5.0:** they have no keys and load by list order, so keep the order of the list.
