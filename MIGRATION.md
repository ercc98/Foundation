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
namespace. Members are identical; the `CreateAssetMenu` paths are `ErccDev/Templates/...` (edit them). They are new
classes, so assets created from the old ScriptableObjects must be recreated.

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
