# UI

A themed uGUI kit: screens with Back, popups, buttons and a few widgets, ready prefabs and four looks. One theme asset changes colours, shapes, fonts, art, motion, sound and vibration. To start, see the [quick start](../ui-quick-start.md).

## Assemblies

| Assembly | Holds | Needs |
|---|---|---|
| `ErccDev.Foundation.UI` | `SafeAreaFitter`. Namespace `ErccDev.Foundation.UI` | Nothing |
| `ErccDev.Foundation.UI.UGUI` | The kit, its prefabs, sprites and looks. Namespace `ErccDev.Foundation.UI.UGUI` | Unity UI. References Audio and Haptics |
| `ErccDev.Foundation.UI.Screens` | The ready screens. Namespace `ErccDev.Foundation.UI.Screens` | Unity UI. References the core |
| `ErccDev.Foundation.Loader.UGUI` | `CurtainSceneLoader` | Unity UI and Addressables |
| `ErccDev.Foundation.UI.Editor` | Menus, game theme setup and inspectors (Editor only) | Unity UI |

The prefabs use TextMeshPro's default font, so import its resources once. If your scripts have their own asmdef, reference `ErccDev.Foundation.UI.UGUI`.

## Theme

A `UiTheme` (**Create > ErccDev > UI > Theme**) groups:

| Field | Holds |
|---|---|
| `palette` | A colour per role (`UiColorToken`): surfaces, ink, the three button functions, locked, chips and so on |
| `style` | The prefab family; for the raised one its sprites, lip depth, tilts and panel measures; for the cut ones their set of shapes |
| `displayFont`, `bodyFont` | TMP fonts. Empty keeps what the prefab has |
| `art` | A `UiArtSet` |
| `motion` | Times in seconds and sizes of the press, entrances and exits |
| `cues` | The sound id and vibration of `Tap`, `Back`, `Locked`, `Place` and `Win` |

`UiThemeProvider`, usually on the canvas, gives its theme to everything below. Left empty it loads `Resources/UiTheme`. Assigning `Theme` at runtime restyles what is on screen. `ThemedGraphic`, `ThemedText`, `ThemedArt` and `ThemedShape` take one colour, font, picture or measure from it.

**ErccDev > UI > Set Up Game Theme** copies a shipped look into your project, because package assets are read only there. If `Resources/UiTheme` already exists it is selected and left as it is.

The `UiPalette` inspector warns when text has less than 4.5:1 contrast, or when a button function loses its colour: advance is green, secondary blue, leave red and locked grey. It only warns.

Sounds play in the `UI` category of the running audio manager. A cue without a sound id, or a scene without a manager, is silent.

## Looks

| Look | Character |
|---|---|
| `Toy` | Thick buttons that sink into a lip, tilted sheets, small overshoot |
| `Flat` | No lip and no tilt, hairline borders, pill buttons |
| `Slash` | Slanted shapes over a strip cut at another angle, large tilted titles in capitals, quick entrances with no overshoot |
| `Arc` | The same screens with straight left sides and round right ones, large curves, upright titles |

`Toy` and `Flat` are the `Raised` family: the same prefabs with another theme. `Slash` and `Arc` are a family each, drawn with meshes instead of sprites; the `Arc` prefabs are variants of the `Slash` ones. A game picks one family and stays in it: colours, fonts and art can change at runtime, the family cannot.

### Fonts of the cut looks

The package ships no fonts, so labels use TextMeshPro's default one, which is wider: they come out smaller than designed. The looks were drawn for these, all under the SIL Open Font License:

| Look | `displayFont` | `bodyFont` |
|---|---|---|
| `Slash` | Sofia Sans Extra Condensed, Black Italic | Archivo |
| `Arc` | Archivo Expanded, Black | Instrument Sans |

Make a TMP font asset of each one and assign it to your theme. The prefabs ask for bold (and italic in `Slash`), which TextMeshPro fakes on top of the font. With a font that is already black or italic, set **Bold Weight**, **Bold Spacing** and **Italic Style** to 0 in its font asset.

## Screens

- `UiScreen` is one screen (it needs a `CanvasGroup`). `isOverlay` keeps the one below visible and blocked; `backTarget` makes Back open another screen instead of closing; `firstSelected` is selected only when a gamepad or keyboard is in use. Override `OnShown`, `OnHidden` and `OnBack`.
- `ScreenNavigator` keeps the stack and reads Escape, Android's Back and the gamepad's east button. Back at the only screen raises `onBackAtRoot`. It reorders its screens, so keep them together under one parent.
- `IScreenNavigator` lets your code, or your own navigator, stand in for it.
- `UiPopup` asks a question with two choices and answers exactly once: `Left`, `Right` or `Dismissed` (Back). `Right` is the safe or forward choice.

## Ready screens

In the three families, under **GameObject > ErccDev > UI**; the menu takes the one of the theme in use. Each one is a prefab with a component of `ErccDev.Foundation.UI.Screens`; `Home` has none, only art slots and buttons. Every part of a component is optional. The families share the components, so the same data and code fill any of them.

The `Slash` and `Arc` screens are built over `Page` or over their own large shapes. The shapes reach the borders of the screen (`Art`), texts and buttons stay in the safe area (`Safe`), and in `Slash` `Home`'s main button draws past the right border while its touch area does not; in `Arc` it closes inside the margin. Their `Arc` versions are variants of the `Slash` ones.

| Prefab | Component | What the game does |
|---|---|---|
| `Home` | none | Hooks its buttons |
| `Settings` | `AudioSettingRow`, `DeviceSettingRow` on its rows | `Bind` the audio service, or nothing |
| `Pause` | `PauseScreen` | `Bind(pauseService, navigator)`; listens to `onRestart` and `onLeave`; assigns a `UiPopup` to ask first |
| `Results` | `ResultScreen` | `Show(ResultData)`; listens to `onReplay`, `onMenu`, `onContext` |
| `Collection`, `CollectionCard` | `CollectionScreen`, `CollectionCard` | `Bind(catalog, service)`; see [Collection](collection.md) |
| `Modes`, `ModeCard` | `ModeScreen`, `ModeCard` | `Show(modes)`; listens to `Played` and `UnlockRequested`, charges, then calls `Set` |
| `Toast` | `UiToastView` | Has a `NotificationManagerBase`; see [Notifications](notifications.md) |
| `Carousel` | `UiCarousel` | Puts its cards in the content |

`ModeScreen.Bind(navigator)` names the navigator its unlock question uses; without it the one of the scene is found. It needs a `UiPopup` too. Its labels are public text fields (`playText`, `unlockText`, `lockedText`, `priceFormat`, `unlockTitle`, `unlockBody`, `unlockConfirm`, `unlockCancel`).

`UiColumnGrid` is a `GridLayoutGroup` that fits as many columns as the width allows, up to a maximum, and shares the width among them. `Collection` and the raised `Settings` use it.

## Curtains

A curtain hides a change of scene: `Cover(screenPoint, covered)` closes it and `Open(opened)` takes it away. They are in `Prefabs/Shared`, for every family, and each theme names one in `curtain`: `GrowCurtain` (`Toy`, `Flat`), `RollAwayCurtain` (`Arc`: a grow curtain that leaves to one side), `BandsCurtain` (`Slash`). `SweepCurtain` is the fourth, tiled with the `curtain/pattern` art. [`CurtainSceneLoader`](loader.md#curtain) uses them; a game with its own shape extends `UiCurtain`.

## Buttons and widgets

| Component | What it does |
|---|---|
| `UiButton` | A `Button` with a kind (`Advance`, `Secondary`, `Leave`), a locked state that still answers (`onLocked`), press, release and icon motion |
| `UiSwitch` | A `Toggle` with a knob and On/Off words; `SetTexts` for other languages. Off uses the grey of a locked button, `Disabled` and `DisabledInk` |
| `UiCounter` | Counts a number up (`Play`) or shows it (`Set`) |
| `UiStars` | Reveals the earned marks one by one |
| `UiProgressBar` | A bar from 0 to 1 |
| `UiIdleNudge` | Moves the main button after a while without input |
| `UiCarousel` | Centres one card at a time: drag, buttons, arrows, d-pad or stick |
| `UiPageDots` | One dot per card of a carousel; a dot with an `Outline` gets the `DotRing` colour |
| `UiEntrance` | How one piece comes in when its screen opens |

The cut families also use `UiCutButton`, the `UiButton` whose press aligns the strip behind with the face.

`UiMotionSettings.Reduced` is a saved setting of the player that turns animations off.

## Prefabs

**GameObject > ErccDev > UI**: `UiCanvas`, `Screen`, `ButtonLarge`, `Button`, `ButtonStack`, `ButtonIcon`, `Panel`, `Chip`, `Stat`, `Stars`, `Reward`, `SettingRow`, `ProgressBar`, `Popup`, `Page`, `Score` and `StatColumn`. The menu takes them from the family of the theme in use, and warns when that family has no such prefab:

| Prefab | Families |
|---|---|
| `Panel`, `ButtonStack` | `Raised` |
| `Page`: a screen with its title, a body and a back row, over a sheet that hangs from the top | `Slash`, `Arc` |
| `Score`: a name over a large number, for the run | `Slash`, `Arc` |
| `StatColumn`: a value over its name, for a dark surface | `Slash`, `Arc` |
| The others | All |

In the cut families, `Button` and `ButtonLarge` have an inactive `Badge` for a count, `Page` an inactive `Side` text at the right of its title, and a `SettingRow` without a slider is one with `SliderSlot` inactive. Titles and labels shrink to fit on one line, down to 15 units; a longer one is cut, so try long languages in the narrow buttons.

A new `Panel` outside a layout has a fixed size; add a `ContentSizeFitter` (vertical, preferred) to fit it to its content. A button's width is its own and does not follow its label.

## Shapes

`UiShape` draws the shape its `Slot` has in the style: a polygon, a rectangle with a radius per corner, or an ellipse cropped to its box, with a turn, a slant and a soft edge of one pixel. It needs no `Mask` and no sprite. Its colour comes from the `ThemedGraphic` next to it.

- `MorphTo` and `Morph` blend it into the shape of another slot.
- `Art` draws a sprite inside, covering the shape without distortion. The sprite must be a full rect.
- The shapes are in the `shapes` list of the `UiStyle`, each with an optional one for landscape. Without a style, or with a slot it lacks, the result is a plain rectangle.

It is not `ThemedShape`, which applies one measure of the raised style (a tilt, the lip, a panel margin) to a rect.

## Art

A `UiArtSet` maps a key to a sprite or a prefab (the prefab wins; it shows in play only). What a set lacks comes from its `fallback`. `tint` colours a white shape like the text around it. The inspector lists the known keys (`UiArtKeys`: `logo`, `emblem`, `hero`, `currency`, `star/on`, `star/off`, `curtain/pattern` and `icon/<name>`); a game adds its own as plain text.

A game's brand is one set: its logo, emblem and the icons it wants different, with the generic set as fallback. The `logo` placeholder of a `ThemedArt` shows the product name while there is no logo.

## Sizes and poses

`UiCanvasScaler` makes one canvas unit one density-independent unit: phones are at least 360 units on the short side and tablets get slightly larger UI.

`UiPoseLayout` moves pieces between `Portrait`, `Compact` (under 700 units tall) and `Landscape`. List the pieces, arrange them in the scene and press **Capture** for each pose. Never list a rect that a layout group drives: move the group's parent.

`SafeAreaFitter` keeps a rect clear of the notch and the home indicator. The `Screen` and `Popup` prefabs already use it.
