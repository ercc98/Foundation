# Decisions

Why the package works the way it does, and when to reconsider. Add an entry when a choice would otherwise be discussed again.

## One core assembly, optional modules apart

**Choice:** everything that needs no extra package lives in `ErccDev.Foundation`. Code that needs Addressables, Cinemachine or Unity UI has its own assembly.

**Why:** those packages are heavy and many games do not use them. Splitting the rest would add references to every game's asmdef without removing a dependency.

**Exceptions:** Save, Input and Audio are their own assemblies, with no dependency on the rest, so each can become a separate package. See the [design notes](saving.md#design-notes) of Save. With Input apart, the core does not need the Input System. To move Audio to its own package, either the core depends on that package or the `audioManager` slot of `FoundationRoot` becomes a generic one, like the loader slot. Tutorial is apart too: see the next entry. Events and Services are in `ErccDev.Foundation.Shared`, so Tutorial can use them without the core.

Haptics and UI are apart for the same kind of reason. Cameras needs haptics without Input, and Input may not reference another Foundation assembly, so Haptics stands alone and `Input.Haptics` bridges the two. The safe area component is needed by more than one module's prefabs.

**Cost:** unused modules such as Achievements are always installed. Below the supported version, an optional module disappears without a warning.

**Reconsider if:** a core module needs a new package.

## Tutorial has its own assembly

**Choice:** since 2.3.0 Tutorial is `ErccDev.Foundation.Tutorial`: always compiled and auto-referenced, with its old namespace, `ErccDev.Foundation.Core.Tutorial`.

**Why:** it can be separated or replaced on its own, and the compiler enforces the boundary of the module. It also keeps the Input System, which `InputActionCondition` needs, out of the core.

**Cost:** an asmdef that references `ErccDev.Foundation` by name must add this one too. The namespace no longer matches the folder. `WiringCheck`, internal to the core, is copied.

**Core:** since 2.7.0 it does not reference the core. It shares Events and Services with it through `ErccDev.Foundation.Shared`, whose namespaces did not change.

**Left for 3.0:** rename the namespace to `ErccDev.Foundation.Tutorial`; delete the obsolete `TutorialContext`; make Save optional behind a progress store interface; make the `EventBus` events opt-in; turn `cloneConditions` on by default; drop `arrowAnimationName`.

**Reconsider if:** the module becomes its own package. Rename the namespace then, in a major version.

## Tutorials share condition assets unless you opt out

**Choice:** `cloneConditions` runs each step on a copy of its condition. It is off by default, and recommended on.

**Why:** a condition asset keeps state while it runs, so two runners that share one would mix their progress. Some 2.x games may hold a reference to the asset and change it while the tutorial runs, and a copy would ignore them.

**Reconsider if:** there is a new major version. It should then be the default.

## The event bus uses strings

**Choice:** `EventBus` identifies events by name and passes a dictionary.

**Why:** modules and assets can refer to an event without sharing a type. `EventCountCondition` depends on this: a designer types the event name in the inspector.

**Cost:** no compile-time checks, and each payload allocates. `FoundationEvents` holds the package's own names to avoid typos.

**Reconsider if:** events are raised every frame. A typed API could be added next to this one.

## Static facades over replaceable services

**Choice:** `SaveService`, `NotificationService` and `HapticsService` (in its own assembly) are static classes over an interface.

**Why:** game code calls them in one line, and tests or platforms can replace the implementation with `SetDefault`.

**Cost:** the dependency is not visible in a class's fields. Static state must be reset for projects that disable domain reload, which the package does at `SubsystemRegistration`.

## Bridges instead of direct references

**Choice:** small components connect modules, for example `CollectionRewardGranter` and the notification sources.

**Why:** a game that does not want the connection does not add the component, and each manager stays focused.

**Cost:** a few more components to wire in the scene.

## Saved ScriptableObjects are keyed by name and type

**Choice:** since 1.5.0 `SaveAllSO` matches objects by asset name and full type name. `ISaveKeyProvider` overrides it.

**Why:** the earlier format matched by list position, so reordering the list loaded data into the wrong object.

**Cost:** renaming the asset, class or namespace orphans the saved data. See [Saving](saving.md).

## Slots are folders

**Choice:** a save slot is the folder `slots/<id>`. `SaveSlots.Select` points `SaveService` and `SaveStore` at it.

**Why:** the file format does not change, game code does not need to know the slot, and a slot is copied or deleted as a unit.

**Cost:** managers that already loaded keep the previous data, so they must load again. The package does not reload them, because it cannot know the default values of a new game.

**Reconsider if:** cloud sync arrives. It may need one file per slot.

## Pool order is not guaranteed

**Choice:** `ObjectPool<T>` wraps `UnityEngine.Pool.ObjectPool` and does not promise which instance comes next.

**Why:** it reuses the engine's implementation. Until 1.6.0 the order was first in, first out.

**Cost:** code must not depend on the order. Reset state in `IPoolable`.

## FoundationRoot is concrete

**Choice:** it has no interface or abstract base, unlike the rest of the package.

**Why:** its job is a fixed startup order. Games change a step by overriding a `Boot*` method.

## Plain prefabs for touch input and tutorials

**Choice:** the package ships neutral prefabs for touch controls and for the tutorial that work as they are. The other modules ship no UI yet: the [UI kit](modules/ui.md) gives their views the parts, not the views themselves.

**Why:** the look is the part that changes most between games, but a joystick that has to be built by hand is not drop-in.

**Cost:** games restyle the prefabs, and each one still writes its own toast view. The tutorial prefab needs TextMeshPro's resources imported once; its overlay draws a rectangular hole with plain quads and moves the hand by code, so there is no shader, stencil or Animator to maintain.

## The UI kit is a new assembly

**Choice:** the kit is `ErccDev.Foundation.UI.UGUI`, and `ErccDev.Foundation.UI` keeps only `SafeAreaFitter`, with no references.

**Why:** prefabs of any module can use the safe area because no asmdef depends on `UI`. Putting the kit there would give it references that every game with a safe area would carry.

**Cost:** two UI assemblies with similar names.

## Navigation lives with uGUI

**Choice:** `ScreenNavigator` is in `UI.UGUI`, behind `IScreenNavigator`.

**Why:** it shows and blocks `CanvasGroup`s. An assembly without the engine would hold one small class.

**Reconsider if:** a second UI system needs the same stack.

## The UI kit uses uGUI

**Choice:** uGUI and TextMeshPro, not UI Toolkit.

**Why:** the games that share the package, and its Input and Tutorial prefabs, already use them.

**Reconsider if:** a game is built on UI Toolkit.

## The base audio manager does not create sources

**Choice:** `AudioManagerBase` uses only the sources you assign. `DefaultAudioManager`, a ready concrete manager, creates the ones you leave empty.

**Why:** a game's own subclass may rely on an empty source meaning "no such category", and creating it would make sounds audible that were silent. A new class has no such past, so it can work as soon as it is added.

**Cost:** two classes instead of one, and a subclass has to choose between them.

## Audio recovery compares with the last frame

**Choice:** after a device change or an interruption, the manager restarts only what was playing in the last frame and is silent now. What was paused is loaded again but stays paused.

**Why:** silence alone is no reason to restart. The game may have stopped the source itself, and music that comes back on its own is worse than music that does not. An engine restart also drops paused sounds, so resuming them later would do nothing.

**Cost:** one small check per playing sound and frame. A loss that Unity does not report is noticed only when the app returns from the background.

**Reconsider if:** a device loses its audio without any notice. Looking for silent loops would catch it, but it would also restart loops the game stopped through their source.

## Input defaults are created at runtime

**Choice:** a component with no settings creates them, and their actions, in memory.

**Why:** there is no asset to find or load, and nothing can be stripped from a build. An assigned asset is never filled in or changed, because that could wake up input in an existing game.

**Cost:** a component that was left without settings on purpose is now active.

## No breaking changes within 2.x

**Choice:** 2.0.0 removed the old API. From here on changes are additive, and removals wait for the next major version after being marked `[Obsolete]`.

**Why:** several games share the package and update at different times.

## The curtain loader has its own assembly

**Choice:** `CurtainSceneLoader` is in `ErccDev.Foundation.Loader.UGUI`, a subclass of `SceneLoader`.

**Why:** the loader must not need Unity UI, and the UI kit must not need Addressables. A game with both gets the curtain by swapping one component.

**Cost:** one more assembly.
