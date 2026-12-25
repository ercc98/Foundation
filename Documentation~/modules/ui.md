# UI

A themed uGUI kit: screens with Back, popups, buttons and a few widgets, ready prefabs and two looks. One theme asset changes colours, shapes, fonts, art, motion, sound and vibration. To start, see the [quick start](../ui-quick-start.md).

## Assemblies

| Assembly | Holds | Needs |
|---|---|---|
| `ErccDev.Foundation.UI` | `SafeAreaFitter`. Namespace `ErccDev.Foundation.UI` | Nothing |
| `ErccDev.Foundation.UI.UGUI` | The kit, its prefabs, sprites and looks. Namespace `ErccDev.Foundation.UI.UGUI` | Unity UI. References Audio and Haptics |
| `ErccDev.Foundation.UI.Editor` | Menus, game theme setup and inspectors (Editor only) | Unity UI |

The prefabs use TextMeshPro's default font, so import its resources once. If your scripts have their own asmdef, reference `ErccDev.Foundation.UI.UGUI`.

## Theme

A `UiTheme` (**Create > ErccDev > UI > Theme**) groups:

| Field | Holds |
|---|---|
| `palette` | A colour per role (`UiColorToken`): surfaces, ink, the three button functions, locked, chips and so on |
| `style` | The prefab family, the sprites, the lip depth, the tilts and the panel measures |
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

Both are the `Raised` family: the same prefabs with another theme.

## Screens

- `UiScreen` is one screen (it needs a `CanvasGroup`). `isOverlay` keeps the one below visible and blocked; `backTarget` makes Back open another screen instead of closing; `firstSelected` is selected only when a gamepad or keyboard is in use. Override `OnShown`, `OnHidden` and `OnBack`.
- `ScreenNavigator` keeps the stack and reads Escape, Android's Back and the gamepad's east button. Back at the only screen raises `onBackAtRoot`. It reorders its screens, so keep them together under one parent.
- `IScreenNavigator` lets your code, or your own navigator, stand in for it.
- `UiPopup` asks a question with two choices and answers exactly once: `Left`, `Right` or `Dismissed` (Back). `Right` is the safe or forward choice.

## Buttons and widgets

| Component | What it does |
|---|---|
| `UiButton` | A `Button` with a kind (`Advance`, `Secondary`, `Leave`), a locked state that still answers (`onLocked`), press, release and icon motion |
| `UiSwitch` | A `Toggle` with a knob and On/Off words; `SetTexts` for other languages |
| `UiCounter` | Counts a number up (`Play`) or shows it (`Set`) |
| `UiStars` | Reveals the earned marks one by one |
| `UiProgressBar` | A bar from 0 to 1 |
| `UiIdleNudge` | Moves the main button after a while without input |
| `UiEntrance` | How one piece comes in when its screen opens |

`UiMotionSettings.Reduced` is a saved setting of the player that turns animations off.

## Prefabs

**GameObject > ErccDev > UI**: `UiCanvas`, `Screen`, `ButtonLarge`, `Button`, `ButtonStack`, `ButtonIcon`, `Panel`, `Chip`, `Stat`, `Stars`, `Reward`, `SettingRow`, `ProgressBar` and `Popup`. The menu takes them from the family of the theme in use.

A new `Panel` outside a layout has a fixed size; add a `ContentSizeFitter` (vertical, preferred) to fit it to its content. A button's width is its own and does not follow its label.

## Art

A `UiArtSet` maps a key to a sprite or a prefab (the prefab wins; it shows in play only). What a set lacks comes from its `fallback`. `tint` colours a white shape like the text around it. The inspector lists the known keys (`UiArtKeys`: `logo`, `emblem`, `hero`, `currency`, `star/on`, `star/off`, `curtain/pattern` and `icon/<name>`); a game adds its own as plain text.

A game's brand is one set: its logo, emblem and the icons it wants different, with the generic set as fallback. The `logo` placeholder of a `ThemedArt` shows the product name while there is no logo.

## Sizes and poses

`UiCanvasScaler` makes one canvas unit one density-independent unit: phones are at least 360 units on the short side and tablets get slightly larger UI.

`UiPoseLayout` moves pieces between `Portrait`, `Compact` (under 700 units tall) and `Landscape`. List the pieces, arrange them in the scene and press **Capture** for each pose. Never list a rect that a layout group drives: move the group's parent.

`SafeAreaFitter` keeps a rect clear of the notch and the home indicator. The `Screen` and `Popup` prefabs already use it.
