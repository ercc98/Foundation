# ErccDev Foundation documentation

Reusable base systems for Unity 6000.2 and newer. This documentation describes version 2.9.0.

## Guides

- [Getting started](getting-started.md): install the package and wire a new game.
- [Architecture](architecture.md): assemblies, layers and how the modules talk to each other.
- [Save quick start](save-quick-start.md): save values, add slots and save during play, in one page.
- [Tutorial quick start](tutorial-quick-start.md) (needs Unity UI): a guided step with a highlight, a hand and text, in one page.
- [Audio quick start](audio-quick-start.md): from a clip to a button that sounds, in one page.
- [UI quick start](ui-quick-start.md) (needs Unity UI): themed screens with Back and a popup, in one page.
- [Saving](saving.md): files and key-value data, slots, background saves, encryption, versioning, and how not to lose it.
- [Decisions](decisions.md): why the package is built the way it is.
- [Migration guide](../MIGRATION.md) and [changelog](../CHANGELOG.md).

## Modules

| Module | Use it to | Namespace (`ErccDev.Foundation...`) |
|---|---|---|
| [FoundationRoot](modules/foundation-root.md) | Start the shared services in a fixed order | `.Core.Bootstrap` |
| [Events](modules/events.md) | Let systems communicate without references | `.Core.Events` |
| [Services and rewards](modules/services-and-rewards.md) | Give conditions and rewards access to your game | `.Core.Services`, `.Core.Rewards` |
| [Achievements](modules/achievements.md) | Unlock achievements with saved progress | `.Core.Achievements` |
| [Collection](modules/collection.md) | Build an album of entries discovered once | `.Core.Collection` |
| [Notifications](modules/notifications.md) | Queue in-game toasts | `.Core.Notifications` |
| [Tutorial](modules/tutorial.md) (own assembly) | Play a sequence of guided steps, with a ready overlay (needs Unity UI) | `.Core.Tutorial`, `.Core.Tutorial.UGUI` |
| [Session and pause](modules/session-and-pause.md) | Start, end, restart and pause a run | `.Core.Gameplay`, `.Core.Pause` |
| [Pooling](modules/pooling.md) | Spawn and recycle prefabs | `.Core.Factories`, `.Core.Pooling` |
| [Haptics](modules/haptics.md) (own assembly) | Vibrate the device with presets | `.Core.Haptics` |
| [Animations](modules/animations.md) | React to the end of a clip | `.Core.Animations` |
| [Validation](modules/validation.md) | Find duplicate ids | `.Core.Validation` |
| [Audio](modules/audio.md) (own assembly) | Play sounds by id, store volumes and recover from interruptions | `.Audio` |
| [UI](modules/ui.md) (own assemblies) | Themed screens, popups, buttons, widgets and a safe area; all but the safe area need Unity UI | `.UI`, `.UI.UGUI` |
| [Input](modules/input.md) | Read swipe, tap, long press, pan, pinch, twist, steering, an on-screen joystick and gamepad | `.Input` |
| [Touch quick start](modules/touch-quick-start.md) (needs Unity UI) | Add touch controls, drag objects and move the camera | `.Input`, `.UI` |
| [Rendering](modules/rendering.md) | Make sprites face the camera | `.Rendering` |
| [Loader](modules/loader.md) (needs Addressables) | Load scenes with progress events | `.Loader` |
| [Splash](modules/splash.md) (needs Addressables) | Play a logo, then load a scene | `.Bootstrap` |
| [Cameras](modules/cameras.md) (needs Cinemachine) | Shake the camera | `.Cameras` |

Saving has its own [guide](saving.md) (`.Core.Save`).
