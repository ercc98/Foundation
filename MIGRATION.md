# Migration guide

Versions 2.4 to 2.7 were not released on their own: 2.8.0 includes them. Coming from 2.3, read every section from 2.3 → 2.4 to 2.7 → 2.8.

## 2.7 → 2.8: audio comes back after an interruption

Most games have nothing to do. Your `AudioManagerBase` subclass keeps its sources, calls and saved volumes.

- **Your subclass declares its own `OnEnable`**: you get the warning `CS0114`. Add `override` and call `base.OnEnable()`. Without it, only the recovery after a device change is lost.
- If your subclass already declares `OnAudioRecovered`, or your `SoundGroup` subclass declares `OnValidate` or `FindDuplicateIds`, you get the warning `CS0108` or `CS0114`: rename yours, or add `override` and call the base method.

Also check these, if your game depends on them:

- Loops and controlled sounds now come back after a device change or an interruption. If your game already restarts its music in `AudioSettings.OnAudioConfigurationChanged`, delete that code. An instant `PlayLoop` only starts the loop once more, but one with a fade crossfades the loop with itself.
- A `SoundGroup` edited in Play Mode is now heard. `StopLoop` by id compares ids, so it still finds a loop after its group was edited.

## 2.6 → 2.7: Events and Services have their own assembly

`EventBus`, `FoundationEvents`, `IServiceContext`, `ServiceContext` and `GameContext` moved from `ErccDev.Foundation` to the new assembly `ErccDev.Foundation.Shared`. Tutorial no longer references the core.

- **Your own asmdef references `ErccDev.Foundation` and uses one of those types**, directly or through achievement, reward or tutorial signatures (`SetContext`, `TutorialCondition.Initialize`, `Reward.Grant`): add `ErccDev.Foundation.Shared` to its references. Otherwise it fails with `CS0012` or `CS0246`.
- **Your asmdef only used the tutorial and referenced `ErccDev.Foundation` for those types**: `ErccDev.Foundation.Shared` replaces it.
- **Your scripts are in `Assembly-CSharp`** (no asmdef): nothing to do.

Scripts keep their GUIDs and the namespaces are unchanged.

Also check this, if your game depends on it:

- `TutorialStep` has the new serialized fields `targetId`, `handMotion` and `textKey`. If a subclass already serializes a field with one of these names, rename yours: Unity does not serialize it twice.

## 2.5 → 2.6: save slots and background saves

Nothing to do. Existing saves load as they are, and every existing call stays synchronous.

- To use slots in a released game, copy the old save into one. The [saving guide](Documentation~/saving.md#save-slots) shows how.
- If you subclass `JsonFileSaveService` and replace its save methods, replace `SaveObjectAsync`, `SaveSOAsync` and `SaveAllSOAsync` too. Otherwise the async calls skip your code. If you already declare members with those names, you get the warning `CS0108`: rename yours or add `new`.

## 2.4 → 2.5: Haptics has its own assembly, input works without a config

The Haptics module (`ErccDev.Foundation.Core.Haptics`) moved from `ErccDev.Foundation` to the new assembly `ErccDev.Foundation.Haptics`.

- **Your own asmdef references `ErccDev.Foundation` and uses `HapticsService` or `IHapticsService`**: add `ErccDev.Foundation.Haptics` to its references. Otherwise it fails with `CS0012` or `CS0246`.
- **Your scripts are in `Assembly-CSharp`** (no asmdef): nothing to do.

Scripts keep their GUIDs and the namespace is unchanged.

Also check these, if your game depends on them:

- An input component or a `VirtualJoystick` left without a config used to do nothing. It now creates default settings and works. If you meant it to be off, disable or remove it. An assigned config behaves as before.
- If you subclass an input component and replace `Awake` without calling the base method, it gets no defaults.
- If you subclass `InputModule<T>`, `VirtualJoystick` or `PanInputSystem` and already declare `CreateDefaultConfig`, `OnDestroy`, `StartTouch`, `EndTouch`, `IsTouching`, `PointerPosition` or `StartPosition`, you get the warning `CS0108` or `CS0114`: rename yours, or add `new` or `override` and call the base method.

## 2.3 → 2.4: Audio has its own assembly

The Audio module (`ErccDev.Foundation.Audio`) moved from `ErccDev.Foundation` to the new assembly `ErccDev.Foundation.Audio`.

- **Your own asmdef references `ErccDev.Foundation` and uses any Audio type** (`AudioManagerBase`, `IAudioService`, `SoundGroup`...): add `ErccDev.Foundation.Audio` to its references. Otherwise it fails with `CS0012` or `CS0246`.
- **Your scripts are in `Assembly-CSharp`** (no asmdef): nothing to do.

Scripts keep their GUIDs and the namespace is unchanged, so scenes, prefabs, sound groups and saved volumes need nothing.

Also check these, if your game depends on them:

- Without an Audio Mixer, volumes and mute now scale the sources. A saved volume below 1 that had no effect becomes audible.
- If you subclass `AudioManagerBase` and declare your own `Start`, `OnDisable`, `OnApplicationPause` or `OnApplicationQuit`, you get the warning `CS0114`: add `override` and call the base method.

## 2.2 → 2.3: Tutorial has its own assembly

The Tutorial module (`ErccDev.Foundation.Core.Tutorial`) moved from `ErccDev.Foundation` to the new assembly `ErccDev.Foundation.Tutorial`.

- **Your own asmdef references `ErccDev.Foundation` and uses any Tutorial type**: add `ErccDev.Foundation.Tutorial` to its references. Tutorial types alone do not need `ErccDev.Foundation.Save`.
- **Your scripts are in `Assembly-CSharp`** (no asmdef): nothing to do.

Scripts keep their GUIDs and the namespace is unchanged, so scenes, prefabs, assets and saved progress need nothing.

Also check this, if your game depends on it:

- An exception thrown by `ITutorialStepUI.Hide` or by a condition's `Cleanup` is now logged and the tutorial continues. It used to reach the code that called `NextStep` or `SkipTutorial`, so a `try`/`catch` there no longer sees it.

And this, if you subclass `TutorialRunnerBase`:

- It has new members: `Started`, `StepStarted`, `StepCompleted`, `StepSkipped`, `Ended`, `LastEndReason`, `CurrentCondition`, `TutorialId`, `ResetProgress`, `ResolveResumeIndex`, `cloneConditions`, `resumeFromSavedStep` and `tutorialId`. If your class already declares one, you get the warning `CS0108` or `CS0114`: rename yours, or add `new` or `override`. A serialized field with the same name must be renamed, because Unity does not support serializing it twice.
- The runner reads the condition through `CurrentCondition` and no longer calls `TutorialStep.Initialize`, `IsCompleted` and `Cleanup`. If you replace `StartStep` without calling the base method, it still runs on the step as before.

## 2.1 → 2.2: Input has its own assembly

The Input module (`ErccDev.Foundation.Input`, and `InputModule<T>` / `IInputModule<T>`) moved from `ErccDev.Foundation` to the new assembly `ErccDev.Foundation.Input`.

- **Your own asmdef references `ErccDev.Foundation` and uses any Input type**: add `ErccDev.Foundation.Input` to its references. Add `ErccDev.Foundation.Input.UGUI` too if you use `VirtualJoystick` or `EventSystemPointerUIFilter`.
- **Your scripts are in `Assembly-CSharp`** (no asmdef): nothing to do.

Scripts keep their GUIDs and namespaces are unchanged, so scenes, prefabs and settings assets need nothing.

Also check these, if your game depends on them:

- Disabling a swipe, steering or pinch component during a touch now raises `EndTouch` or `PinchEnded`. A disabled gamepad component raises `ButtonReleased` for what was held, even if another component still uses the action.
- A component no longer disables an action that your code had already enabled, or that another component still uses. If you relied on that, disable the action yourself.
- In the Editor, pinch now responds to left Alt + left mouse button. Set `mouseSimulation` to `Off` in its settings to avoid it.

## 2.0 → 2.1: Save has its own assembly

The Save module (`ErccDev.Foundation.Core.Save`) moved from `ErccDev.Foundation` to the new assembly `ErccDev.Foundation.Save`.

- **Your own asmdef references `ErccDev.Foundation` and uses any Save type** (`SaveService`, `ISaveService`, `GameDataServiceBase`...): add `ErccDev.Foundation.Save` to its references. Otherwise it fails with `CS0012` or `CS0246`.
- **Your scripts are in `Assembly-CSharp`** (no asmdef): nothing to do.

Scripts keep their GUIDs and namespaces are unchanged, so scenes, prefabs, assets and save files need nothing.

Also check these, if your game depends on them:

- The copy of an unreadable save file is now `.corrupt` (it was `.bak`). `.bak` is now the previous good file, and it is restored automatically.
- If you delete save files with `File.Delete`, use `SaveService.Delete` instead. A plain `File.Delete` leaves the `.bak`, so the next load restores the old save.
- `SaveObject` with a primitive, string, enum, array or list now saves the value. It used to write `{}`.

# Migrating from 1.x to 2.0

2.0.0 removes everything 1.8.0 deprecated and applies the breaking changes below. Compile on 1.8.x first: every
`CS0618` warning names the replacement. Scripts keep their GUIDs, so assets and scenes that reference
Foundation components or ScriptableObjects keep working; only code needs edits.

## Removed (deprecated in 1.8.0)

### `GameEvents` → `GameSessionController` or your own EventBus events
```csharp
// before
GameEvents.GameStarted += OnStarted;  GameEvents.GameOver += OnOver;  GameEvents.RaiseGameStarted();

// after: instance events on your session controller
session.SessionStarted += OnStarted;  session.SessionEnded += OnOver;  session.StartSession();

// or, when you need a global channel with no reference
EventBus.StartListening("gameStarted", payload => OnStarted());
EventBus.Trigger("gameStarted");
```
`GameEvents` was global and static; the session events are per instance, so listeners need a reference.

### `ICollectible`, `SettingsData`, `PlayerProfileData` → your own types
Import the **Deprecation Templates** sample (`ErccDev.Foundation.Samples.Templates`) and move the files into your game
namespace. Members are identical; the `CreateAssetMenu` paths are `ErccDev/Templates/...` (edit them).

**Existing assets: re-point them, don't recreate them.** They are new classes with a new script GUID, so old assets show a
missing script. With the project under version control, replace the old GUID with the one in your copy's `.cs.meta` in the
`m_Script` line of each `.asset`. The values and every reference to the asset are kept.

| Old script | GUID in 1.x |
|---|---|
| `SettingsData` | `24a43b12bd971d74cb6e215137a4fb43` |
| `PlayerProfileData` | `053226bf002d1524faecbaeea8f2d95f` |

**Existing saves: convert the keys before the first load, or that data is lost.** Since 1.5.0 `SaveAllSO` (and so
`GameDataServiceBase`) stores each ScriptableObject under `asset name|full type name`. Moving the class to your namespace
changes the key: the old entry is not loaded (only a warning is logged) and the next save overwrites the file. Keep the
asset names, and rename the type in the file once, before loading:
```csharp
// in your GameDataServiceBase subclass (System.IO; default JSON service and folder)
protected override void Awake()
{
    MigrateSaveKeys();   // before base.Awake(), which loads
    base.Awake();
}

void MigrateSaveKeys()
{
    string path = Path.Combine(Application.persistentDataPath, FileName);
    if (!File.Exists(path)) return;

    string json     = File.ReadAllText(path);
    string migrated = json.Replace("|ErccDev.Foundation.Data.SettingsData",      "|" + typeof(SettingsData).FullName)
                          .Replace("|ErccDev.Foundation.Data.PlayerProfileData", "|" + typeof(PlayerProfileData).FullName);
    if (migrated != json) File.WriteAllText(path, migrated);
}
```
Files written before 1.5.0 have no keys and load by list order: keep the order of `BuildObjects()`. The same loss happens
whenever you rename a saved asset, its class or its namespace. To avoid it, implement `ISaveKeyProvider` with a fixed
`SaveKey`; adding it to an object that already has saves also changes its key (to `key:<SaveKey>`), so convert those too.

### `TutorialManagerBase` / `TutorialTriggerStepBase` → `TutorialRunnerBase`
Subclass `TutorialRunnerBase` and use its opt-in flags: `stepsWaitForNextStep` (trigger-gated flow), `tutorialMover`,
`disableOnEnd` + `endDisableDelay`. A trigger that starts steps:
```csharp
[RequireComponent(typeof(Collider))]
class ZoneTrigger : MonoBehaviour
{
    [SerializeField] TutorialRunnerBase tutorial;
    bool _triggered;
    void Awake() => GetComponent<Collider>().isTrigger = true;
    void OnTriggerEnter(Collider c)
    {
        if (_triggered || !c.CompareTag("Player")) return;
        _triggered = true;
        tutorial.NextStep();
    }
}
```
Differences: gated `NextStep()` only starts the next step and is ignored while a step is active (use `SkipTutorial()`);
without the flag `NextStep()`/`SkipTutorial()` act only on `skippable` steps; the old manager always disabled its
GameObject 6 s after the end, the runner needs `disableOnEnd`; `tutorialMoverPrefab` is now `tutorialMover`, so
reassign it on your prefabs.

`CompleteStep()` has no equivalent to override. To react when a step completes (not when it is skipped), compare the step
around `base.Update()`. It runs after the next step has started, and misses a step asset listed twice in a row:
```csharp
protected override void Update()
{
    var step = currentStep;
    base.Update();
    if (step != null && currentStep != step) OnStepCompleted(step);   // your method
}
```

## Breaking changes in 2.0

### `IAchievementContext` / `ITutorialContext` removed → `IServiceContext`
Change the parameter type in your overrides; the members (`TryGet<T>`, `Get<T>`) are the same.
```csharp
// before
public override void Initialize(ITutorialContext context)  { ... }
public override void Grant(IAchievementContext context)    { ... }
// after
public override void Initialize(IServiceContext context)   { ... }
public override void Grant(IServiceContext context)        { ... }
```
`using ErccDev.Foundation.Core.Services;`. A class that implemented either interface now implements `IServiceContext`.
`GameContext` is a plain `ServiceContext` with a fluent `Add`; `TutorialContext` is kept as a separate sealed type with the same body, marked `[Obsolete]` (removed in 3.0): use `GameContext` or `ServiceContext`.
A class that implemented `IAchievementContext` / `ITutorialContext` changes its base list to `IServiceContext`, and explicit implementations are renamed:
```csharp
// before: bool IAchievementContext.TryGet<T>(out T service) { ... }
// after:  bool IServiceContext.TryGet<T>(out T service)     { ... }
```
This also resolved the namespace cycle between `Core.Services` and Achievements/Tutorial: Services no longer references them.

### `Reward` / `IReward` moved
`ErccDev.Foundation.Core.Achievements` → `ErccDev.Foundation.Core.Rewards` (folder `Core/Rewards`). Add
`using ErccDev.Foundation.Core.Rewards;`. Reward assets keep working (same script GUIDs).

### `GameDataServiceBase` moved
`ErccDev.Foundation.Services` → `ErccDev.Foundation.Core.Save` (folder `Core/Save`).

### `ErccDev.Foundation.Pause` → `ErccDev.Foundation.Core.Pause`
`IPauseService` and `PauseService` only change namespace.

### Cinemachine and Addressables are no longer dependencies
`package.json` declares only the Input System. `ErccDev.Foundation.Cameras` (Cinemachine 3.1.6 up to 4.0),
`ErccDev.Foundation.Loader` and `ErccDev.Foundation.Bootstrap` (Addressables 2.7.4 up to 3.0) compile only when the package is
installed in your project (`versionDefines` + `defineConstraints`: `FOUNDATION_CINEMACHINE`, `FOUNDATION_ADDRESSABLES`).
If you use Camera shake, SceneLoader or the splash, add the packages to your own `Packages/manifest.json`.
The ranges are the versions 1.x pinned: **below the floor the module silently drops out** (no warning, then "type not found" errors in your code). Update the package or relax the range in the asmdef.
