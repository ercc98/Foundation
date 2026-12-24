# Saving

`SaveService` saves whole files, and `SaveStore` saves single values by key. Both are static facades. By default they write JSON files to `Application.persistentDataPath`.

New here? Start with the [quick start](save-quick-start.md).

The module is one assembly, `ErccDev.Foundation.Save`, that depends only on Unity. Its namespace is `ErccDev.Foundation.Core.Save`.

## Which call to use

| You want to save | Call | Identified by |
|---|---|---|
| Single values: coins, settings, flags | `SaveStore.Set` / `SaveStore.Get` | Key |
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

`SaveObject` also accepts a primitive, string, enum, array or list. Dictionaries, sets and polymorphic lists need [Newtonsoft](#newtonsoft). The default serializer cannot save them: a dictionary or set passed directly logs a warning, but one in a field of your class is skipped without any message.

To change the shape of your data after a release, see [Versioning and migration](#versioning-and-migration).

## Key-value store

```csharp
SaveStore.Set("coins", 10);
int coins = SaveStore.Get("coins", 0);

SaveStore.Set("profile", new Profile { name = "Ana" });   // any type the serializer supports
SaveStore.Flush();                                        // write now
```

- **Values live in memory.** `Set` does not touch the disk. The store is written when the app is paused, when it quits, and when you call `Flush`.
- **Flush at your checkpoints.** A crash loses what was set since the last flush. `SaveStore.AutoFlushInterval = 30f` also writes every 30 seconds.
- **Values are copies.** Changing an object after `Set`, or the one `Get` returned, does not change the store. Call `Set` again.
- **Values set while quitting may be late.** The quit flush runs before `OnDisable` and `OnDestroy`. If you call `Set` there, call `Flush` too.
- **Use the same type to read and write a key.** A value that cannot be read as the requested type logs a warning and gives the default.

All the keys share one file, `savestore.json`. Open another one when a group of values has its own life:

```csharp
ISaveStore stats = SaveStore.Open("stats.json");
stats.Set("level", 3);
SaveStore.FlushAll();   // every open store
```

Always spell the file name the same way. Two spellings of one file, such as `Stats.json` and `stats.json` on Windows, are two stores that overwrite each other.

`SaveStore.Configure(storage, serializer)` changes the folder, the file options and the serializer. Call it before the first use. It flushes and drops the stores that were open, so do not keep an `ISaveStore` reference across it.

Use the store from the main thread only.

## Save slots

`SaveSlots` gives each slot its own folder, `slots/<id>`, and sends `SaveService` and `SaveStore` there. The rest of your code does not change.

```csharp
SaveSlots.Select("slot1", "Ana");   // nothing is created until the first save
SaveSlots.List();                   // SaveSlotInfo: Id, Title, SavedAtUtc, PlayTime; the newest first
SaveSlots.Deselect();               // back to the service and store used before the first Select
SaveSlots.Delete("slot1");          // the whole folder
```

- **Choose the slot in a menu scene**, before the scene with your data. Managers such as `GameDataServiceBase` load once, in `Awake`. One that already loaded keeps the old values and saves them into the new slot on pause.
- **Reset your ScriptableObjects for a new game.** Loading changes nothing when the slot has no file yet, so the assets keep the values of the previous slot.
- **Do not keep an `ISaveStore` reference** across `Select` or `Deselect`: it still writes to the old place.
- **A write error while changing slots** is logged and raises `SaveService.WriteFailed`, and the unsaved values of that `SaveStore` are lost, as with `SaveStore.Configure`. To handle it, call `SaveStore.Flush()` first: it throws.
- **Ids** have 1 to 64 letters (a to z), digits, `-` or `_`. Two ids that differ only in case are refused, because Windows and macOS would share the folder.
- **The selected slot cannot be deleted**, because a pause would write it back. Call `Deselect` first.
- **Encryption, version and serializer** do not come from the ones you gave `SaveService`. Pass them with `SaveSlots.Configure(options, serializer)` at startup.
- **`slot.json`** holds the title, the time of the last save and the play time. It is always plain text, so a menu can list encrypted slots. Its name is reserved inside a slot.
- **File names stay inside the slot.** With a slot selected, a name that leads out of its folder, such as `../other/run.json` or a full path, throws `ArgumentException`.
- **Play time** counts the time with the slot selected, not the time in the background. It is written with each save.

For data shared by every slot, such as purchases, open a store on the root:

```csharp
var shared = new FileSaveStore(new SaveFileStorage(), "shared.json");   // keep one instance
shared.Set("noAds", true);
shared.Flush();   // your own store: nobody flushes it for you
```

To move a save made before you had slots, copy it once:

```csharp
if (SaveService.TryLoadObject<RunStats>("run-stats.json", out var old))   // no slot selected yet
{
    SaveSlots.Select("slot1");
    SaveService.SaveObject(old, "run-stats.json");
}
```

## Saving in the background

`SaveObjectAsync`, `SaveSOAsync`, `SaveAllSOAsync` and `SaveStore.FlushAsync` return a `Task` and do the slow part on another thread:

| Where | What |
|---|---|
| Main thread, during the call | Your data becomes text. Later changes are not saved |
| Worker | Compression, encryption and the disk |

- **The newest data wins.** Two pending saves of one file become one, with the newest text. A synchronous save, a load, `Exists` or `Delete` of that file first deals with what is pending, so you can mix them.
- **Pause and quit stay synchronous.** They finish everything before they return. While paused and while quitting, async calls write at once.
- **Never call `.Wait()` or `.Result`.** Use `await`, which continues on the main thread, or ignore the task.
- **Errors:** the task fails, the error is logged once and `SaveService.WriteFailed` is raised on the main thread. The automatic flushes of `SaveStore` raise it too, also on pause and quit. The previous file stays. A `SaveStore` is dirty again, so the next flush retries. A wrong file name, or data that cannot be serialized, throws at once.
- **Automatic flushes:** `SaveStore.AutoFlushInBackground = true` makes those of `AutoFlushInterval` use the worker.
- **Your own `ISaveTransform` must be thread-safe** and must not use the Unity API. The built-in ones are ready.
- **Very large data still costs time on the main thread**, to become text. Split it into several files.
- **A custom `ISaveService`** saves synchronously here until it also implements `IAsyncSaveService`. If you subclass `JsonFileSaveService` and replace its save methods, replace the async ones too, or they skip your code.
- **Web builds** have no threads, so async calls write at once.

## Save Data window

**ErccDev > Save > Save Data** lists the files of this package under `persistentDataPath`, by folder and slot, with their `.bak`, `.tmp` and `.corrupt` copies. Select one to see its content. Reading a file never changes it, and the window cannot edit.

- Compressed files open directly. For encrypted ones choose your `SaveSecuritySettings` asset; the window remembers which one, never its passphrase.
- **Delete File**, **Delete Slot** and **Delete All** ask first. In Play Mode the game may write the files again.
- Files of other tools that also end in `.json` are listed too, and **Delete All** includes them: read the list it shows.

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

Adding a key to a class that already has saves also changes its identity, to `key:settings`. In that case convert the file first: replace the old key with the new one in the JSON text, before the first load.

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

Work on a runtime copy, or reset the assets before you build.

## Exists and Delete

```csharp
if (SaveService.Exists("run-stats.json")) ShowContinueButton();
SaveService.Delete("run-stats.json");
```

- `Exists` is also true when only the `.bak` is left, because a load would restore it.
- `Delete` removes the file and its `.tmp`, `.bak` and `.corrupt` copies. It returns true when the file existed.
- `Delete` throws an `ArgumentException` when the name points outside the save folder (`..` or an absolute path).
- Do not delete save files with `File.Delete`. It leaves the `.bak`, so the next load brings the old save back.
- A custom `ISaveService` supports them by also implementing `ISaveFileOps`. Without it, both calls log a warning and return false.

To empty the key-value store use `SaveStore.Default.Clear()` and then `Flush()`. Deleting its file does not clear the values in memory.

## Versioning and migration

Give the files a schema version and a migrator:

```csharp
public class SaveMigrator : ISaveMigrator
{
    public string Migrate(string fileName, int fromVersion, int toVersion, string json)
    {
        if (fileName == "run-stats.json" && fromVersion < 2)
            json = json.Replace("\"bestScore\"", "\"highScore\"");
        return json;
    }
}

var options = new SaveFileOptions { SchemaVersion = 2, Migrator = new SaveMigrator() };
var storage = new SaveFileStorage(null, options);
SaveService.SetDefault(new JsonFileSaveService(storage, null));
SaveStore.Configure(storage);
```

- The migrator receives the JSON text before it is parsed, only for files older than `SchemaVersion`. Files written without a version count as 0.
- The next save stores the current version.
- A file newer than the game loads anyway, with a warning.
- If the migrator throws, the file counts as unreadable.
- The version belongs to the storage, so every file of that storage shares it. The migrator receives the file name to tell them apart.
- For the key-value store, the JSON is the container: a list of `key` and `value` pairs, where each value is JSON text.

With a schema version, compression or encryption, files get a 10-byte header and are no longer plain text. Versions of the package before 2.1 cannot read them.

## Encryption and integrity

Create a settings asset with **Create > ErccDev > Save > Security Settings**, set a passphrase of 16 characters or more and choose `encrypt`, `compress` or both. Then configure both facades at startup:

```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
private static void ConfigureSave()
{
    var security = Resources.Load<SaveSecuritySettings>("SaveSecurity");
    var storage  = new SaveFileStorage(null, security.ToOptions());
    SaveService.SetDefault(new JsonFileSaveService(storage, new NewtonsoftSaveSerializer()));
    SaveStore.Configure(storage, new NewtonsoftSaveSerializer());
}
```

Do it in `BeforeSceneLoad`, because components such as `GameDataServiceBase` load in `Awake`. Without Newtonsoft installed, pass `null` instead of `new NewtonsoftSaveSerializer()`.

**What it protects.** The key ships inside the game, so this stops casual save editing and detects tampering. It is not real secrecy. Do not rely on it for purchases or leaderboards.

- Files use AES-256 with an HMAC-SHA256 tag. An edited file fails the check and the `.bak` is loaded instead.
- You can turn it on in a game that is already released: existing plain files still load and are encrypted on the next save. For the same reason, a plain file that a player writes by hand is accepted too.
- The check covers the saved data, not the 10-byte header.
- `ToOptions` throws when `encrypt` is on and the passphrase is empty.
- Do not change the passphrase after a release: existing saves become unreadable.
- Keep the asset and the passphrase out of public repositories.

Add your own step by implementing `ISaveTransform` with a free flag (4, 8, 16, 32, 64 or 128) and adding it to `SaveFileOptions.Transforms`.

## Newtonsoft

Install `com.unity.nuget.newtonsoft-json` (3.2.1 or newer, below 4.0) and the assembly `ErccDev.Foundation.Save.Newtonsoft` compiles on its own. `NewtonsoftSaveSerializer` is in the namespace `ErccDev.Foundation.Core.Save.NewtonsoftJson`.

It adds `Dictionary`, `HashSet` and polymorphism to `SaveObject`, `TryLoadObject` and `SaveStore`. ScriptableObjects keep using `JsonUtility`.

For lists of a base type, list the concrete classes. No other class is created from a file:

```csharp
new NewtonsoftSaveSerializer(typeof(Sword), typeof(Potion));
```

- It saves the same fields as `JsonUtility`: public ones and private ones with `[SerializeField]`. Properties are ignored.
- It reads what the default serializer wrote, so you can switch after a release. The exception is a class saved as `null`, which the default serializer writes as empty text: here it counts as unreadable.
- Switching back works for plain classes only, not for single values, arrays or lists.
- Delegates and references to Unity objects are skipped, also in arrays, lists and other generic collections.
- Unity types without public fields (`Rect`, `Bounds`, `Vector2Int`, `Vector3Int`, `RectInt`, `BoundsInt`, `LayerMask`, `AnimationCurve`, `Gradient`) are not supported and throw when you save. Store their values in your own fields. Check this before you switch a released game, because `JsonUtility` does save them.
- On IL2CPP with managed stripping set to Medium or High, keep the constructors and fields of your own save classes with `[Preserve]` or a `link.xml`.

## Replace the service

Pass any `ISaveService` to `SaveService.SetDefault` before something loads, for example to save to the cloud. To change only the folder, the file format or the serializer, keep `JsonFileSaveService` and pass it a `SaveFileStorage` and an `ISaveSerializer`.

For save slots use [`SaveSlots`](#save-slots) instead of swapping the service yourself.

## What to expect

- **Interrupted writes:** files are written to a temporary file and then swapped, so a crash does not leave half a file.
- **Backups:** the previous version of each file stays next to it as `.bak`.
- **Unreadable files:** the `.bak` is loaded and restored automatically, and the bad file is kept as `.corrupt`. If the backup cannot be read either, ScriptableObjects keep their current data, `TryLoadObject` returns false and a `SaveStore` opens empty.
- **Locked files:** if another program blocks the file, the `.bak` is loaded but the file is not replaced.
- **Empty files:** they count as unreadable, except in `TryLoadObject` with a class and the default serializer: there an empty file is what `SaveObject` writes for `null`.
- **Write errors:** a full disk or missing permission throws. Catch it where you save. The automatic flushes of `SaveStore` log the error, raise `WriteFailed` and try again later.
- **Performance:** the plain calls are synchronous. During play use the [async ones](#saving-in-the-background), and do not save every frame.
- **Files from before 1.5.0:** they have no keys and load by list order, so keep the order of the list.

Two events tell you what happened on a load, with the file name (`WriteFailed`, for background saves, is [above](#saving-in-the-background)):

```csharp
SaveService.FileRecovered += file => Debug.Log($"{file}: the last save was lost, the previous one is loaded");
SaveService.FileCorrupt   += file => ShowLostProgressMessage();
```

Subscribe before the first load. A backup is one save old, so tell the player only if that matters in your game.

## Design notes

Why the module works this way, for whoever changes it.

- **Own assembly, no dependencies.** The code uses only `System` and `UnityEngine`, and reports through plain C# events. It can become a separate package by moving one folder. Keep it that way: `SaveAssemblyTests` fails if a reference is added.
- **`ISaveService` does not grow.** A new member would break every custom service. New capabilities go in their own interface, as `ISaveFileOps`, `IAsyncSaveService` and `IAsyncSaveStore` did.
- **Plain JSON by default.** With no options, files are byte for byte what 2.0 wrote, so an older build can still read them. The header appears only when a feature needs it.
- **HMAC next to AES.** AES alone hides the data but does not notice changes: an edited file decrypts to garbage, or to something that looks valid. The tag is checked before decrypting, and a failure takes the same path as any unreadable file.
- **ScriptableObjects stay on `JsonUtility`.** Loading overwrites an existing asset in place. Newtonsoft creates new objects and cannot fill a ScriptableObject correctly.
- **Newtonsoft is optional.** Many games do not need it, and it adds build size. It lives in its own assembly, which compiles only when the package is installed.
- **Fields only with Newtonsoft.** Following the rules of `JsonUtility` keeps the files of plain classes compatible in both directions, and avoids the endless loop of properties such as `Vector3.normalized`.
- **Known types only.** A save file can be edited by the player, so it must not choose which classes are created.
- **One queue for every file.** Phones gain nothing from parallel writes, and with one worker the order is easy to reason about. Whoever touches a file claims its path first, so an old write can never land after a newer one.
- **Text is made on the main thread.** `JsonUtility` on Unity objects, and any custom serializer, may use the Unity API. The text is also the snapshot.
- **The store keeps serialized text.** It makes `Set` a snapshot, lets it detect that nothing changed, and lets a file hold values of any type.

## Using it with Foundation

- **Assembly:** if your own asmdef references `ErccDev.Foundation` and uses any Save type, add `ErccDev.Foundation.Save` too. See [MIGRATION.md](../MIGRATION.md).
- **`FoundationRoot`:** if your `ISaveService` is a `MonoBehaviour`, assign it there instead of calling `SetDefault`.
- **Achievements, Collection and Tutorial** save their progress through `SaveService`, so they use the folder, encryption and version you configure. They load in `Awake`: configure in `BeforeSceneLoad`.
- **Collection progress** is a ScriptableObject, so Play Mode changes stay in the asset. The Collection page shows how to reset it.
- **Moving from 1.x:** [MIGRATION.md](../MIGRATION.md) has a method that converts saved keys. You can adapt it when you rename a class.
