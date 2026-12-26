# UI quick start

One page from an empty scene to a screen that opens another one. It needs Unity UI (`com.unity.ugui`) and TextMeshPro's resources (**Window > TextMeshPro > Import TMP Essential Resources**). The details are in the [UI page](modules/ui.md).

The **UI Kit** sample (Package Manager > ErccDev Foundation > Samples) shows the result: home, a fake run with pause, settings and a popup, in the four looks. Its `UIScreens` scene shows the [ready screens](modules/ui.md#ready-screens) with a choice of curtain.

## Six steps

1. **ErccDev > UI > Set Up Game Theme.** Pick a starting look: `Toy` or `Flat` (raised), `Slash` or `Arc` (cut). The look decides which prefabs the menu creates, so choose the style before you build screens. It copies the look to `Assets/UI`, with the theme in `Resources/UiTheme`, so every canvas of the game uses it.
2. **GameObject > ErccDev > UI > UiCanvas.** A canvas with the scaler, the theme provider and the screen navigator. An `EventSystem` is added if the scene has none.
3. With the canvas selected, **GameObject > ErccDev > UI > Screen**, twice. Name them `Home` and `Settings`, put them under the canvas and deactivate `Settings`.
4. Drag `Home` into the navigator's **First** field.
5. Under `Home/Safe`, add a **Button**. In its **On Click**, call `ScreenNavigator.Push` with `Settings`.
6. Press Play. Click the button, then press Escape (Android's Back) to return.

## From code

```csharp
using ErccDev.Foundation.UI.UGUI;

navigator.Push(settings);     // opens a screen
navigator.Back();             // one level back; false when nothing could close
navigator.Reset(home);        // leaves only the home screen

popup.Ask(navigator, new UiPopupContent
{
    title = "Leave the run?",
    left  = "Leave",       leftKind  = UiButtonKind.Leave,
    right = "Keep going",  rightKind = UiButtonKind.Advance
}, answer => { if (answer == UiPopupResult.Left) navigator.Reset(home); });
```

`Back` returns a bool, so it does not show in a Button's **On Click** list: call it from a script.

The popup is the **Popup** prefab: put it next to the screens, under the same parent, and leave it inactive.

## Before a build

Try the screens in the Game view at a tall phone size, a short one (under 700 units) and, if the game rotates, in landscape. Then try them on a phone: sizes come from the screen's dpi, which the Editor does not reproduce.
