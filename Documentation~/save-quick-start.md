# Save quick start

One page to save a mobile game. The details are in the [saving guide](saving.md).

## 1. Save a value

No setup, no component:

```csharp
using ErccDev.Foundation.Core.Save;

SaveStore.Set("coins", 10);
int coins = SaveStore.Get("coins", 0);
```

The value is written when the app is paused and when it quits. Call `SaveStore.Flush()` at your checkpoints too, because a crash loses what came after the last write.

## 2. Add save slots

```csharp
SaveSlots.Select("slot1", "Ana");   // in the menu, before you load the game scene
SaveStore.Set("coins", 10);         // the same code as before, now inside the slot

foreach (var slot in SaveSlots.List())
    Debug.Log($"{slot.Title}: {slot.SavedAtUtc.ToLocalTime():g}, {slot.PlayTime:hh\\:mm}");

SaveSlots.Deselect();               // back in the menu
SaveSlots.Delete("slot1");
```

Choose the slot before the scene that loads your data. A manager that already loaded keeps the values of the previous slot, and would save them into the new one.

## 3. Save during play without a frame hitch

```csharp
await SaveService.SaveObjectAsync(run, "run.json");   // a [Serializable] class
await SaveStore.FlushAsync();                         // the values of SaveStore
```

You can also ignore the task. Listen to errors in one place:

```csharp
SaveService.WriteFailed += (file, error) => ShowMessage("The game could not be saved. Is the storage full?");
```

Never call `.Wait()` or `.Result` on these tasks. If the player leaves the app, pause finishes the pending writes.

## 4. Look at the files

Open **ErccDev > Save > Save Data**. It shows every save file of the project, also compressed and encrypted ones, and deletes files, slots or everything.

For a working scene, import the **Save Slots** sample from the Package Manager.
