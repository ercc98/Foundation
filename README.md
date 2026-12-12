# ErccDev Foundation

ErccDev Foundation provides a set of reusable Unity utilities intended to speed up common gameplay, audio, and scene-management tasks across projects.

## Features
- **Core**: Event bus, object factories, pooling helpers, save-system primitives, pause and gameplay-session services, tutorials, and lightweight animation helpers.
  - **Achievements**: Achievement + Reward system with shared `Reward` assets.
  - **Collection**: Persistent compendium/album driven by an authored `CollectionCatalog` ScriptableObject — the single source of truth shared by the manager and any game-side UI.
  - **Notifications**: Generic in-game toast queue that shows one unlock at a time, with optional source bridges for achievements and collections.
- **Audio**: Service wrapper for playing SFX and music with minimal boilerplate, configured via ScriptableObject sound groups.
- **Input**: Touch abstractions plus swipe detection, 2-axis steering (`SteeringTouchInputSystem`), and two-finger pinch (`PinchInputSystem`) for zoom.
- **Loader**: Helpers for scene loading and transition orchestration.
- **Cameras / Rendering**: Camera shake profiles and a billboard sprite renderer.

## Installation (UPM via Git URL)
1. Open Unity and navigate to **Window → Package Manager**.
2. Click the **+** button and select **Add package from git URL...**.
3. Enter the repository URL: `https://github.com/ercc98/Foundation.git`.
4. Click **Add** to install the package.

### Manifest snippet
If you prefer editing `Packages/manifest.json` directly, add the dependency:

```json
"dependencies": {
  "com.erccdev.foundation": "https://github.com/ercc98/Foundation.git",
  // ...other dependencies
}
```

## Usage notes
- Utilities are organized by module (Core, Audio, Input, Loader, Cameras, Rendering); import the namespace relevant to the system you want to use.
- Components are designed to be drop-in and lightweight—check the corresponding module folders for examples and prefab assets.
- The package follows standard Unity assembly definition conventions so it can be safely included in editor and runtime assemblies.
- Assemblies: the core `ErccDev.Foundation` has no Cinemachine or Addressables dependency, and `package.json` no longer declares them. `ErccDev.Foundation.Cameras` (Cinemachine 3.1.6 up to 4.0), `.Loader` (Addressables 2.7.4 up to 3.0) and `.Bootstrap` (splash, needs Loader) are optional, auto-referenced assemblies that compile only when their package is installed in your project (`versionDefines` + `defineConstraints`); on a version below those floors the module silently drops out. Install Cinemachine/Addressables yourself if you use them; an asmdef that references `ErccDev.Foundation` by name must add the ones it uses.
- Quick start: add a `FoundationRoot` (menu `ErccDev/Foundation/Create Foundation Root`) and assign only the services you need. Import the **Quick Start** sample from the Package Manager for a working scene.

## Contributing
Issues and pull requests are welcome. Please follow Unity C# coding conventions and keep module-specific changes scoped to their respective folders.

