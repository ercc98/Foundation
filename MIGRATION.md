# Migrating from 1.x to 2.0

1.8.0 only **deprecates**: every marked type keeps compiling and behaving as before, with a warning
(`CS0618`) that names its replacement. 2.0 removes them and applies the breaking changes listed at the end.
Fix the warnings on 1.8.x and the 2.0 upgrade is mostly mechanical.

## Deprecated in 1.8.0 (removed in 2.0)

### `GameEvents` → `GameSessionController` or your own EventBus events
```csharp
// before
GameEvents.GameStarted += OnStarted;
GameEvents.RaiseGameStarted();

// after: instance events on your session controller
session.SessionStarted += OnStarted;   // GameSessionController / IGameSessionLifecycle
session.SessionEnded   += OnOver;      // replaces GameOver
session.StartSession();

// or, when you need a global channel with no reference
EventBus.StartListening("gameStarted", payload => OnStarted());
EventBus.Trigger("gameStarted");
```

Note: `GameEvents` is global and static; the session events are per instance, so listeners need a reference to the controller.

### `ICollectible` → your own contract
No core replacement. Copy the template from the **Deprecation Templates** sample
(`ErccDev.Foundation.Samples.Templates.ICollectible`) into your game namespace.

### `SettingsData`, `PlayerProfileData` → your own ScriptableObjects
Copy the templates from the **Deprecation Templates** sample into your game. The fields and members are identical,
so existing code only changes its `using`. The `CreateAssetMenu` paths changed to `ErccDev/Templates/...`; edit them after copying. Note: they are separate classes, so assets created from the old
ones must be recreated (or re-pointed) in your game; the package never referenced them.
```csharp
// before
using ErccDev.Foundation.Data;
// after (your copy, in your namespace)
using MyGame.Data;
```

### `TutorialManagerBase` / `TutorialTriggerStepBase` → `TutorialRunnerBase`
The runner now covers the manager's features (all opt-in, off by default):
`stepsWaitForNextStep` (trigger-gated flow), `tutorialMover`, and `disableOnEnd` + `endDisableDelay`.
```csharp
// before: TutorialManagerBase + TutorialTriggerStepBase on a trigger collider
// after: a TutorialRunnerBase (stepsWaitForNextStep on) + your own trigger that calls NextStep()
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
Until you migrate, `TutorialTriggerStepBase` also works with a `TutorialRunnerBase` in gated mode (it only needs `ITutorialManager`).

Behavior differences to check:
- Gated `NextStep()` only starts the next step; it is ignored while a step is active (the manager skipped it). Use `SkipTutorial()` to skip.
- Without `stepsWaitForNextStep`, `NextStep()` skips the current step only if it is `skippable` (the manager skipped any step); `SkipTutorial()` is likewise ignored on a non-skippable step, unless the runner is waiting between steps.
- The manager always disabled its GameObject 6 s after the end; the runner only does so with `disableOnEnd = true` (delay `endDisableDelay`).
- Serialized fields are renamed: `tutorialMoverPrefab` becomes `tutorialMover`. Reassign it (and the new flags) on your prefabs after switching components.

## Not deprecated yet (direct 2.0 change)
There is no warning-free replacement in 1.8.0, so these change in 2.0 without a deprecation period.

- **`IAchievementContext` / `ITutorialContext` → `IServiceContext`.** Both already inherit `IServiceContext`
  (and `GameContext` implements both), but conditions and rewards still declare them in `Initialize(...)`, `Grant(...)`
  and `SetContext(...)`. In 2.0 those signatures take `IServiceContext`: change the parameter type in your overrides.

## Planned for 2.0 (not applied in 1.8.0)
- `Reward` / `IReward` move to `ErccDev.Foundation.Core.Rewards`.
- `GameDataServiceBase` moves to `Core/Save`.
- Namespace `ErccDev.Foundation.Pause` becomes `ErccDev.Foundation.Core.Pause`.
- Cinemachine and Addressables leave the `package.json` dependencies; the optional asmdefs (Cameras, Loader, Bootstrap)
  are gated by `versionDefines` + `defineConstraints`, so they compile only when the package is installed.
- The `Core.Services.GameContext` namespace cycle with Achievements and Tutorial is resolved.
