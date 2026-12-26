# ErccDev Foundation

## Purpose
A reusable Unity package of "solid base" scripts the author drops into **new game projects to save time**.
The goal is a library of classes commonly needed across games (events, audio, input, saving, pooling,
scene loading, tutorials, cameras, etc.) so each new project starts from a tested foundation instead of scratch. Favor general, reusable, drop-in
designs over game-specific logic.

Package: `com.erccdev.foundation` · Unity `6000.2` · depends on InputSystem (declared in `package.json`);
Addressables, Cinemachine and Newtonsoft (`com.unity.nuget.newtonsoft-json`) are optional (the Loader/Bootstrap, Cameras and Save.Newtonsoft assemblies compile only when the game installs them), and so are uGUI and its TextMeshPro (`com.unity.ugui`, for Input.UGUI, Tutorial.UGUI and UI.UGUI). Assembly: `ErccDev.Foundation`, root namespace `ErccDev.Foundation`.
Distributed via UPM git URL: `https://github.com/ercc98/Foundation.git`.

## Layout
- `Runtime/` — the library, organized by module. Each file's namespace is `ErccDev.Foundation.<Module>...`.
  - `Core/` — Factories, Pooling, Save (+ `GameDataServiceBase`), Pause, Gameplay,
    Animations, Rewards (shared `Reward` assets), Achievements, Collection (driven by an authored `CollectionCatalog` SO — the
    single source of truth for the manager and any game-side UI), Notifications.
  - `Audio/`, `Input/` (gamepad, swipe, steering, tap, pan, pinch, twist, joystick), `Loader/`, `Cameras/`, `Rendering/`,
    `Bootstrap/` — explore the folder for the contracts.
  - `Core/Bootstrap` (`FoundationRoot`) and `Core/Validation` (`IdValidator`) are new in 1.7.0.
  - `Loader/` (Addressables), `Cameras/` (Cinemachine) and `Bootstrap/` (splash) are their own assemblies
    (`ErccDev.Foundation.Loader|Cameras|Bootstrap`), gated by `versionDefines` + `defineConstraints` so they compile only when
    Addressables/Cinemachine are installed; core must not reference them. Their tests live in their own gated test asmdefs.
  - `Core/Save/` is its own assembly, `ErccDev.Foundation.Save`, always compiled and referenced by core. It may use only `System.*` and
    `UnityEngine.*`, never another Foundation type (`SaveAssemblyTests` checks it). `Core/Save/NewtonsoftJson/`
    (`ErccDev.Foundation.Save.Newtonsoft`) is gated by Newtonsoft the same way as the optional modules.
    Background writes go through `SaveWriteQueue`. Writes on pause and quit stay synchronous: when those callbacks return, nothing may be
    pending. Never call Unity or game code (logs included) inside its locks.
  - `Editor/Save/` (`ErccDev.Foundation.Save.Editor`, Editor only, references only `ErccDev.Foundation.Save`) holds the Save Data window. Reading a
    file there never changes it. Its tests live in `Tests/EditMode/Save` with their own asmdef.
  - `Audio/` is its own assembly, `ErccDev.Foundation.Audio`, always compiled and referenced by core (only `FoundationRoot` uses it). It may use only
    `System.*` and `UnityEngine.*`, never another Foundation type (`AudioAssemblyTests` checks it), so it can become its own package. Its tests have their own asmdef.
    `DefaultAudioManager` is the ready concrete manager and creates the category sources left empty; `AudioManagerBase` never does. `Editor/Audio/`
    (`ErccDev.Foundation.Audio.Editor`, references only Audio) holds its inspector, id picker and menus.
  - `Input/` is its own assembly, `ErccDev.Foundation.Input`, always compiled and self-contained so it can become its own package: it
    references only the Input System, never another Foundation assembly, and core must not reference it or the Input System
    (`AssemblyGatingTests` checks it). `Input/UGUI/` (`ErccDev.Foundation.Input.UGUI`) is gated by uGUI like the optional modules.
    `InputModule<T>` lives in `Input/Module` and keeps its legacy namespace `ErccDev.Foundation.Core.Input`. Its tests have their own asmdefs.
  - `Haptics/` is its own assembly, `ErccDev.Foundation.Haptics`, with no Foundation references; core does not reference it, Cameras does.
    Its namespace stays `ErccDev.Foundation.Core.Haptics`. `Input/Haptics/` (`ErccDev.Foundation.Input.Haptics`) is the only bridge and
    references just Input and Haptics. The native code (`Haptics/Plugins/iOS`, `AndroidHaptics.cs`) is not covered by the tests.
  - `UI/` (`ErccDev.Foundation.UI`, `SafeAreaFitter`) has no references. Prefabs may use `SafeAreaFitter`, but no runtime or editor asmdef (tests aside) may reference
    `ErccDev.Foundation.UI`.
  - `UI/UGUI/` (`ErccDev.Foundation.UI.UGUI`, the themed UI kit) is gated by uGUI like the optional modules. It references Audio and
    Haptics, never core. Prefabs live in `Prefabs/<family>` (`Raised`, `Slash` and `Arc`; the `Arc` ones are variants of `Slash`, so change
    the base first) and shipped looks in `Themes/`. `Editor/UI/`
    (`ErccDev.Foundation.UI.Editor`, same gate) holds its menus, theme setup and inspectors; its EditMode tests live in
    `Tests/EditMode/UI`, the PlayMode ones in `Tests/PlayMode/UI/UGUI`.
  - `UI/Screens/` (`ErccDev.Foundation.UI.Screens`, the components of the ready screens) has the same gate. It joins the kit and core, so neither
    references the other; its exact reference list is checked by a gating test. The screen prefabs live with the kit, in `UI/UGUI/Prefabs/<family>`.
    Its tests live in `Tests/PlayMode/UI/Screens`.
  - `Loader/UGUI/` (`ErccDev.Foundation.Loader.UGUI`, `CurtainSceneLoader` and its prefab) references Loader and `UI.UGUI` and is gated by both
    uGUI and Addressables. The curtains themselves belong to the kit (`UI/UGUI/Motion`, `Prefabs/Shared`). Its tests live in `Tests/PlayMode/Loader/UGUI`.
  - `Editor/Input/` (`ErccDev.Foundation.Input.Editor`, gated by uGUI) holds the menu for the prefabs in `Runtime/Input/UGUI/Prefabs`.
  - `Shared/` (`ErccDev.Foundation.Shared`, Events and Services) has no Foundation references; core and Tutorial reference it. Its
    namespaces stay `ErccDev.Foundation.Core.Events` and `.Core.Services` (`SharedAssemblyTests`).
  - `Tutorial/` is its own assembly, `ErccDev.Foundation.Tutorial`, always compiled. It references Shared, Save and the Input System (for
    `InputActionCondition`), never core or `ErccDev.Foundation.Input*`, and core must not reference it (`CoreAssemblyTests`, `TutorialAssemblyTests`).
    Its namespace stays `ErccDev.Foundation.Core.Tutorial`. Its tests live in `Tests/PlayMode/Tutorial` with their own asmdef.
  - `Tutorial/UGUI/` (`ErccDev.Foundation.Tutorial.UGUI`, overlay and prefab) is gated by uGUI like the optional modules and uses
    TextMeshPro (part of `com.unity.ugui` 2.0). `Editor/Tutorial/` (`ErccDev.Foundation.Tutorial.Editor`, same gate) holds its menu.
- `Editor/` - editor-only assembly `ErccDev.Foundation.Editor` (menu items, validators).
- `Samples~/` - UPM samples (not imported by Unity); author them in a temp folder under `Assets/`, then copy here.
- `Tests/PlayMode/` — PlayMode tests mirroring the Runtime folder structure
  (`ErccDev.Foundation.Tests.asmdef`).
- `Tests/EditMode/` - EditMode tests for editor-only code (`ErccDev.Foundation.Editor.Tests.asmdef`); run with `--mode editmode`.

## Design principles
- **Follow SOLID.** Keep classes single-responsibility, depend on the interfaces (the `IThing` abstractions),
  keep base classes open for extension via `virtual`/`abstract` members, and keep interfaces small and focused.
  This is the primary architectural target for the library.
- **But conserve the author's code personality.** Do NOT rewrite working code into a generic/textbook style.
  Preserve the existing voice: terse static facades and helpers, aligned-assignment formatting, `switch`
  expressions for category lookups, `?.`/null-guard early returns, lightweight `DontDestroyOnLoad` singletons,
  region-comment banners (`// ---------- Static API ----------`), and concise XML summaries. Apply SOLID by
  extending and shaping new code to fit this style — not by imposing a different one.

## Conventions (match these when adding code)
- **Interface + base class pairs**: ship an `IThing` interface alongside an abstract `ThingBase : MonoBehaviour`
  so games subclass/wire in the editor. See `AudioManagerBase`, `CameraShakerBase`, `TutorialRunnerBase`,
  `NotificationManagerBase` (`INotificationService`).
  When a module can work without game code, also ship a ready concrete class next to the base (`DefaultAudioManager`).
- **Static facades over swappable services**: e.g. `SaveService` is a static class wrapping a swappable
  `ISaveService` (`SetDefault(...)` for tests/encryption/cloud). `EventBus` exposes a static API over a
  `DontDestroyOnLoad` singleton. `NotificationService` is a static facade that pushes any toast in one line.
- **Segregate interfaces by concern**: when one component serves several roles, split the contract so consumers
  depend only on what they need. See touch input — shared touch-level state lives on `ITouchInput`
  (`IsTouching`, `PointerPosition`, `StartTouch`/`EndTouch`), while per-axis steering is split into
  `IHorizontalTouchInput` (`SteeringX`, `MovedLeft`/`MovedRight`) and `IVerticalTouchInput`
  (`SteeringY`, `MovedUp`/`MovedDown`); `SteeringTouchInputSystem` implements all three. Likewise each
  distinct gesture gets its own focused contract rather than overloading one — `IPinchInput` (two-finger
  pinch) is separate, so a future rotate/multi-finger gesture would be its own interface + system too.
- **ScriptableObject-driven config**: sound groups, swipe/touch configs, camera shake profiles, tutorial config
  are SOs authored in the editor.
- **Lightweight & drop-in**: minimal dependencies between modules; keep changes scoped to the relevant module folder.
- Namespaces follow folder path under `ErccDev.Foundation`.

## Working in this repo
- **Branches**: `develop` is the default branch and the target of every feature/fix PR (never commit to it directly). `main` holds releases only: release = PR `develop` -> `main`, then tag `vX.Y.Z` (the `v` prefix is used by every tag) and a GitHub release on the merge commit. Both branches are protected.
- Unity project root is two levels up (`ErccDevCorePackage`); this `Foundation` folder is the package under `Assets/`.
- Drive the Unity editor (compile, run tests, execute C#) via the `unity:unity-cli` skill (Unity CLI), not an MCP server.
- Run the PlayMode tests with the Editor open: `unity command test run --mode playmode --async-tests true`, then poll `unity command test status` until done.
- Requires the `unity` CLI on the PATH and the Unity Editor open on the host project (`ErccDevCorePackage`); the CLI cannot run tests without it.
- When adding a feature, add a matching PlayMode test under `Tests/PlayMode/<Module>/`;
  use `Tests/PlayMode/Input/` as the model for structure and style.
- Versioning: keep `package.json` `version` and `CHANGELOG.md` in sync on release (a hook blocks `gh pr create` when they differ).
- For Input System, Cinemachine, Addressables, Newtonsoft and uGUI, check the docs for the version in `package.json` (Input System) or in the optional asmdefs' `versionDefines` (Cinemachine, Addressables, Newtonsoft, uGUI) (context7 MCP if available) before writing code; don't rely on memory.
- Whenever a new dependency is added to `package.json` or an optional asmdef's `versionDefines`, add it to the list above so it is also looked up via context7.
- **Compatibility**: 2.0.0 was the breaking release (see MIGRATION.md); from here on no breaking API changes within 2.x, prefer additive changes. Supports Unity 6000.2 and newer only.
