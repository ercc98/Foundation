# ErccDev Foundation

ErccDev Foundation provides a set of reusable Unity utilities intended to speed up common gameplay, audio, and scene-management tasks across projects.

**Version 2.9.0** · Unity 6000.2+ · requires the Input System. Upgrading from 1.x? Read [MIGRATION.md](MIGRATION.md) and the [CHANGELOG](CHANGELOG.md).

**Documentation:** [start here](Documentation~/index.md) for the setup guide, architecture, saving guide and a page per module.

## Features
- **Core**: Event bus (`EventBus`, with the package's event names in `FoundationEvents`), object factories and pooling (`IPoolable`), saving (`SaveService`, `SaveStore`, `GameDataServiceBase`), pause and gameplay-session services, and lightweight animation helpers.
  - **Save** (own assembly, `ErccDev.Foundation.Save`): JSON files with automatic backup restore, a cached key-value store (`SaveStore.Set("coins", 10)`), optional schema versions with migration, gzip and AES encryption with an integrity check, and an optional Newtonsoft serializer for dictionaries, sets and polymorphism. Save slots (`SaveSlots.Select("slot1")`), background saves during play (`SaveObjectAsync`) and a window to look at the files (`ErccDev/Save/Save Data`). See the [quick start](Documentation~/save-quick-start.md) and the [saving guide](Documentation~/saving.md).
  - **FoundationRoot** (`Core/Bootstrap`): drop-in bootstrap that wires only the services you assign (EventBus, Save, Notifications, Audio, Loader); menu `ErccDev/Foundation/Create Foundation Root`.
  - **Services** (`IServiceContext`, `ServiceContext`, `GameContext`): one type-keyed service registry handed to achievement conditions, rewards and tutorial steps.
  - **Achievements**: Achievement system with persistent progress; conditions and rewards receive an `IServiceContext`.
  - **Rewards** (`Core.Rewards`): shared `Reward` ScriptableObject assets and the `IReward` contract.
  - **Collection**: Persistent compendium/album driven by an authored `CollectionCatalog` ScriptableObject — the single source of truth shared by the manager and any game-side UI.
  - **Notifications**: Generic in-game toast queue that shows one unlock at a time, with optional source bridges for achievements and collections.
- **Audio** (own assembly, `ErccDev.Foundation.Audio`): Service wrapper for playing SFX and music with minimal boilerplate, with loop fades, clip variations, a master volume, handles to control each sound and positional playback, configured via ScriptableObject sound groups. `DefaultAudioManager` works when added, `SoundPlayer` plays from a Button without code, and loops come back after a device change or when the app returns from the background. See the [quick start](Documentation~/audio-quick-start.md).
- **Tutorial** (own assembly, `ErccDev.Foundation.Tutorial`): `TutorialRunnerBase` plays a sequence of `TutorialStep` assets (condition + UI) and reports its progress with C# and EventBus events. Ready-made conditions for an EventBus event, an Input Action or a timer, plus `TutorialSignal` for buttons. Optional trigger-gated stepping, persistence, resuming from the last step, a mover object and disable on end. With Unity UI, a ready prefab highlights a target with a hole, a hand and text. See the [quick start](Documentation~/tutorial-quick-start.md) and the [tutorial page](Documentation~/modules/tutorial.md).
- **Input** (own assembly, `ErccDev.Foundation.Input`): swipe with direction and speed, tap / double tap / long press, pan and flick, pinch, twist, 2-axis steering and gamepad, each behind its own interface. Pinch and twist can be tested with the mouse in the Editor, and touches that start over UI can be ignored. Components work with no config asset, expose UnityEvents, and can drag objects or pan and zoom the camera. With Unity UI installed you also get an on-screen joystick, touch buttons, ready prefabs and automatic touch or gamepad switching. See the [touch quick start](Documentation~/modules/touch-quick-start.md) and the [input page](Documentation~/modules/input.md).
- **Haptics** (own assembly, `ErccDev.Foundation.Haptics`): five presets with native iOS and Android feedback and a saved user setting. See the [haptics page](Documentation~/modules/haptics.md).
- **UI** (own assemblies): a safe area component (`ErccDev.Foundation.UI`) and, with Unity UI, a themed kit (`ErccDev.Foundation.UI.UGUI`): screens with Back, popups, buttons and widgets, ready prefabs, four looks in two styles (`Toy` and `Flat`, raised; `Slash` and `Arc`, cut) and swappable art. See the [quick start](Documentation~/ui-quick-start.md) and the [UI page](Documentation~/modules/ui.md).
- **Loader** (optional, needs Addressables): Helpers for scene loading and transition orchestration, with load events.
- **Bootstrap** (optional, needs Loader): splash screen controller base.
- **Cameras** (optional, needs Cinemachine) / **Rendering**: Camera shake profiles and a billboard sprite renderer.
- **Editor**: menu items to create a `FoundationRoot` and to validate duplicate ids in collection catalogs and achievements; clip preview, a sound id picker and validation for sound groups.

## Samples
Import them from **Package Manager → ErccDev Foundation → Samples**:
- **Quick Start**: a scene with `FoundationRoot`, notifications, a collection and input.
- **Touch Controls**: on-screen stick and buttons, objects to drag, camera pan and zoom, and haptic buttons.
- **Save Slots**: a menu with three slots, a coin counter saved in the background, delete and back.
- **Guided Tutorial**: the tutorial prefab with a tap, a swipe and a world object step. Needs TMP Essential Resources.
- **Audio Basics**: music, three effects on buttons without code, volume sliders and mute.
- **UI Kit**: home, pause over a fake run, settings and a popup, with buttons that go through the four looks and swap the brand. Needs TMP Essential Resources.
- **Deprecation Templates**: copy-paste versions of the types removed in 2.0 (`ICollectible`, `SettingsData`, `PlayerProfileData`).

## Installation (UPM via Git URL)
1. Open Unity and navigate to **Window → Package Manager**.
2. Click the **+** button and select **Add package from git URL...**.
3. Enter the repository URL pinned to a release tag: `https://github.com/ercc98/Foundation.git#v2.9.0`. Without a revision Unity installs the default branch (`develop`), which can be unstable; `#main` follows the latest release.
4. Click **Add** to install the package.

### Manifest snippet
If you prefer editing `Packages/manifest.json` directly, add the dependency:

```json
"dependencies": {
  "com.erccdev.foundation": "https://github.com/ercc98/Foundation.git#v2.9.0",
  // ...other dependencies
}
```

## Usage notes
- Utilities are organized by module (Core, Tutorial, Audio, Input, Loader, Bootstrap, Cameras, Rendering); import the namespace relevant to the system you want to use.
- Components are designed to be drop-in and lightweight—apart from the touch control, tutorial and UI prefabs and `DefaultAudioManager`, subclass or add the components yourself, and see the samples for wired scenes.
- The package follows standard Unity assembly definition conventions so it can be safely included in editor and runtime assemblies.
- Assemblies: the core `ErccDev.Foundation` has no Cinemachine or Addressables dependency, and `package.json` no longer declares them. `ErccDev.Foundation.Cameras` (Cinemachine 3.1.6 up to 4.0), `.Loader` (Addressables 2.7.4 up to 3.0) and `.Bootstrap` (splash, needs Loader) are optional, auto-referenced assemblies that compile only when their package is installed in your project (`versionDefines` + `defineConstraints`); on a version below those floors the module silently drops out. `ErccDev.Foundation.Save` is always compiled and `ErccDev.Foundation.Save.Newtonsoft` needs Newtonsoft Json (`com.unity.nuget.newtonsoft-json` 3.2.1 up to 4.0). `ErccDev.Foundation.Audio` is always compiled and has no dependencies. `ErccDev.Foundation.Input` is always compiled and depends only on the Input System; `ErccDev.Foundation.Input.UGUI` needs Unity UI (`com.unity.ugui` 2.0.0 up to 3.0). `ErccDev.Foundation.Tutorial` is always compiled, and `ErccDev.Foundation.Tutorial.UGUI` needs Unity UI. `ErccDev.Foundation.UI.UGUI` needs Unity UI too. `ErccDev.Foundation.Shared` (events and services) is always compiled. `ErccDev.Foundation.Haptics`, `.UI` and `.Input.Haptics` are always compiled too. Install Cinemachine/Addressables yourself if you use them; an asmdef that references `ErccDev.Foundation` by name must add the ones it uses.
- Saving: `SaveAllSO` and `GameDataServiceBase` identify each ScriptableObject by asset name and full type name. Renaming a saved asset, its class or its namespace drops its saved data, unless the class implements `ISaveKeyProvider` from the start.
- Quick start: add a `FoundationRoot` (menu `ErccDev/Foundation/Create Foundation Root`) and assign only the services you need. Import the **Quick Start** sample from the Package Manager for a working scene.

## Tests
PlayMode tests live in `Tests/PlayMode` (mirroring `Runtime`) and EditMode tests in `Tests/EditMode`. The Save, Audio, Input, Haptics, UI and Tutorial tests have their own assemblies. The Loader, Cameras, Bootstrap, Save.Newtonsoft and Input.UGUI tests have test assemblies that compile only with the matching optional package. Run them from the Test Runner, or with `unity command test run --mode playmode|editmode`.

## Branches and releases
- `develop` is the default branch: all work lands here through pull requests from feature branches.
- `main` only holds released code. A release is a pull request from `develop` to `main`, followed by the tag `vX.Y.Z` and a GitHub release on the merge commit.
- Both branches are protected (pull request required, no force-push, no deletion).

## Contributing
Issues and pull requests are welcome; open them against `develop`. Please follow Unity C# coding conventions and keep module-specific changes scoped to their respective folders.

