# Tutorial quick start

A guided step (dimmed screen, hole over a button, animated hand, text) that ends when the player taps the button. Needs Unity UI (`com.unity.ugui` 2.x) and TextMeshPro's resources (**Window > TextMeshPro > Import TMP Essential Resources**, once per project).

The **Guided Tutorial** sample (Package Manager > ErccDev Foundation > Samples) shows the result with three steps.

## Four steps

1. **GameObject > ErccDev > Tutorial > Tutorial.** Adds the prefab, and an `EventSystem` if the scene has none.
2. Select your button, then **GameObject > ErccDev > Tutorial > Mark as Target**. Its name becomes its id (`PlayButton`).
3. Create a step (**Create > ErccDev > Tutorial > Tutorial Step**): set `targetId` to that id, write `instructionText`, choose `handMotion` = `Tap`. Create a condition (**Create > ErccDev > Tutorial > Conditions > Target Tapped**) and assign it to the step. Leave the condition's `targetId` empty to use the step's, so one asset serves every tap step.
4. Add the step to the runner on the Tutorial object and press Play.

To play it only once, give the runner a `saveKey`. With [save slots](saving.md#save-slots), select the slot before the tutorial starts: each slot keeps its own progress.

## Other steps

| Step | Set |
|---|---|
| Tap a world object | Mark it as a target. It needs a `Renderer`. Its camera is `Camera.main`, or the one on the `TutorialTarget` |
| Swipe or hold anywhere | No `targetId`, a `handMotion`, and another [condition](modules/tutorial.md#built-in-conditions). Nothing is dimmed or blocked |
| A panel that is still closed | The `targetId`. The text shows and the highlight appears when the target is enabled |

## Localization

Set a step's `textKey` and give the package a provider. With the Localization package:

```csharp
public class TutorialStrings : ITutorialTextProvider
{
    public string GetText(string key, string fallback) => LocalizationSettings.StringDatabase.GetLocalizedString("Tutorial", key);
}

TutorialText.SetProvider(new TutorialStrings());
LocalizationSettings.SelectedLocaleChanged += _ => TutorialText.Refresh();
```

An empty result, or an exception (which is logged), shows `instructionText`.

## Restyle

Right-click the prefab in the package folder and create a **Prefab Variant** in your project. Change colors, sprites, fonts and sizes there; the variant keeps receiving fixes. Keep the root's scale at 1. The bubble and the skip button stay inside the safe area.

The Canvas sorting order is 1000. A full-screen canvas of yours above it covers the tutorial.
