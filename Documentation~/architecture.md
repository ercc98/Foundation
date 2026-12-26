# Architecture

Foundation is one core assembly; Shared, Save, Audio, Input, Tutorial, Haptics, UI, UI.UGUI and Input.Haptics assemblies; and the optional ones. Games subclass its base classes, configure them with ScriptableObjects and reach the shared services through static facades.

## Assemblies

```mermaid
graph TD
    Game[Your game] --> Core
    Game -.-> Loader
    Game -.-> Cameras
    Game -.-> Splash
    Splash["ErccDev.Foundation.Bootstrap<br/>(splash)"] --> Loader
    Splash --> Core
    Loader["ErccDev.Foundation.Loader"] --> Core
    Cameras["ErccDev.Foundation.Cameras"] --> Core
    Editor["ErccDev.Foundation.Editor<br/>(Editor only)"] --> Core
    Splash --> InputSystem
    Core["ErccDev.Foundation<br/>(core)"] --> Save["ErccDev.Foundation.Save"]
    Core --> Audio["ErccDev.Foundation.Audio"]
    AudioEditor["ErccDev.Foundation.Audio.Editor<br/>(Editor only)"] --> Audio
    Core --> Shared["ErccDev.Foundation.Shared"]
    Game --> Tutorial
    Tutorial["ErccDev.Foundation.Tutorial"] --> Shared
    Tutorial --> Save
    Tutorial --> InputSystem
    Game -.-> TutorialUGUI["ErccDev.Foundation.Tutorial.UGUI"]
    TutorialUGUI --> Tutorial
    TutorialUGUI --> Shared
    TutorialUGUI --> UGUI
    Game --> Input["ErccDev.Foundation.Input"]
    Input --> InputSystem[Input System]
    Game -.-> InputUGUI
    InputUGUI["ErccDev.Foundation.Input.UGUI"] --> Input
    InputUGUI --> UGUI[Unity UI]
    SaveNewtonsoft["ErccDev.Foundation.Save.Newtonsoft"] --> Save
    SaveNewtonsoft --> Newtonsoft[Newtonsoft Json]
    SaveEditor["ErccDev.Foundation.Save.Editor<br/>(Editor only)"] --> Save
    Game -.-> SaveNewtonsoft
    Loader --> Addressables
    Cameras --> Cinemachine
    Cameras --> Haptics["ErccDev.Foundation.Haptics"]
    Game --> Haptics
    Game -.-> UI["ErccDev.Foundation.UI"]
    Game -.-> UIUGUI["ErccDev.Foundation.UI.UGUI"]
    UIUGUI --> Audio
    UIUGUI --> Haptics
    UIUGUI --> UGUI
    UIUGUI --> InputSystem
    UIEditor["ErccDev.Foundation.UI.Editor<br/>(Editor only)"] --> UIUGUI
    Screens["ErccDev.Foundation.UI.Screens"] --> UIUGUI
    Screens --> Core
    LoaderUGUI["ErccDev.Foundation.Loader.UGUI"] --> Loader
    LoaderUGUI --> UIUGUI
    InputHaptics["ErccDev.Foundation.Input.Haptics"] --> Input
    InputHaptics --> Haptics
    Game -.-> InputHaptics
```

- The core never references an optional assembly, nor Tutorial.
- Shared holds Events and Services (their namespaces stay under `.Core`). It depends on nothing, and the core and Tutorial reference it.
- Save is its own assembly and depends on nothing else in Foundation. The reasons are in its [design notes](saving.md#design-notes).
- Save.Editor (Editor only) holds the Save Data window. It references only Save.
- Audio is its own assembly too, and depends only on Unity. The core references it for one reason: `FoundationRoot` starts the audio manager.
- Audio.Editor (Editor only) holds the sound group inspector, the sound id list and the audio menus. It references only Audio.
- Input is its own assembly too. It depends only on the Input System. Only other Input assemblies reference it.
- Haptics depends on nothing else in Foundation. Cameras uses it, and Input.Haptics is the one bridge between it and Input.
- UI holds the safe area component and depends on nothing. No runtime or editor asmdef references it (tests aside); prefabs use it.
- UI.UGUI is the themed UI kit. It references Audio and Haptics for its cues, never the core. UI.Editor (Editor only) holds its menus and inspectors. Both compile only with Unity UI.
- UI.Screens holds the ready screens: it joins the kit and the core, so neither needs the other. Loader.UGUI joins Loader and the kit, and compiles only with Unity UI and Addressables.
- Input.Editor (Editor only) adds the touch control menu, and compiles only with Unity UI.
- Tutorial is its own assembly too, always compiled. It depends on Shared, on Save and on the Input System, but not on the core nor the Input assembly.
- Tutorial.UGUI holds the ready overlay and prefab, and Tutorial.Editor (Editor only) its menu. Both compile only with Unity UI. The prefab uses the UI assembly's safe area component.
- Loader and Bootstrap compile only with Addressables installed, Cameras only with Cinemachine, Save.Newtonsoft only with Newtonsoft Json, and Input.UGUI, Tutorial.UGUI and UI.UGUI only with Unity UI (`versionDefines` and `defineConstraints`).
- Each optional assembly has its own gated test assembly.

## Layers in the core

Dependencies point down, and there are no cycles.

| Layer | Modules | Depends on |
|---|---|---|
| Startup | `FoundationRoot` | Events, Save, Notifications, Audio |
| Bridges | `AchievementNotificationSource`, `CollectionNotificationSource`, `CollectionRewardGranter`, `CollectionCompletionCondition`, `UnlockCollectionEntryReward` | The modules they connect |
| Progression | Achievements, Collection, Notifications | Events and, depending on the module, Save, Services, Rewards and Validation |
| Shared contracts | Rewards | Services |
| Infrastructure | Events, Save, Services, Pooling, Factories, Validation | Nothing, except Factories on Pooling |
| Standalone | Audio, Pause, Gameplay, Animations, Rendering | No other module |

`FoundationRoot` takes the loader as a plain GameObject, so the core needs no reference to the Loader assembly.

## Patterns

| Pattern | Purpose | Example |
|---|---|---|
| Interface and base class | Subclass and override only what you need | `IAudioService`, `AudioManagerBase` |
| Static facade over a replaceable service | Call in one line, swap the implementation | `SaveService.SetDefault(...)` |
| ScriptableObject data | Author content and settings without code | `AchievementDefinition`, `SoundGroup` |
| String event bus | Communicate without references | `EventBus`, `FoundationEvents` |
| Service context | Give conditions and rewards access to the game | `IServiceContext` |
| Optional bridge | Connect two modules that do not know each other | `CollectionRewardGranter` |

## How an achievement unlocks

```mermaid
sequenceDiagram
    participant G as Game
    participant E as EventBus
    participant C as Condition
    participant A as Achievement manager
    participant S as SaveService
    participant N as Notifications
    G->>E: Trigger("enemyKilled")
    E->>C: counts the event
    C->>A: ProgressChanged (autoEvaluate)
    A->>A: Evaluate() and Unlock()
    A->>G: Reward.Grant(context)
    A->>S: saves the progress
    A->>N: OnUnlocked, through the bridge
    A->>E: Trigger("achievementUnlocked")
```

With `autoEvaluate` off, your game calls `Evaluate()` itself.

## Startup and lifetime

`FoundationRoot` runs at execution order -1000 and starts EventBus, Save, Notifications, Audio and Loader, in that order.

Static state resets at `SubsystemRegistration`, so the services also work with domain reload disabled.

## Where it departs from the patterns

- Audio has no static facade. `DefaultAudioManager.Instance` gives access to the manager in the scene.
- `DefaultAudioManager` is a ready concrete manager next to its abstract base, so a game without special needs writes no subclass.
- `GameContext` is a plain class and cannot be assigned in the inspector. [Getting started](getting-started.md#4-connect-your-game-to-conditions-and-rewards) has the adapter.
- `FoundationRoot` is concrete on purpose: you override its `Boot*` steps.
