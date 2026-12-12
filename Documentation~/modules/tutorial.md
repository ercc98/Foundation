# Tutorial

Plays a sequence of steps, each with a text, an optional animation name and a condition that completes it. Namespace: `ErccDev.Foundation.Core.Tutorial`.

## Set up

1. Write a condition for what the player must do:

```csharp
using UnityEngine;
using ErccDev.Foundation.Core.Services;
using ErccDev.Foundation.Core.Tutorial;

public interface IPlayerActions { int Jumps { get; } }

[CreateAssetMenu(menuName = "My Game/Tutorial/Jump")]
public class JumpCondition : TutorialCondition
{
    private IPlayerActions _player;
    private int _start;

    public override void Initialize(IServiceContext context)
    {
        if (context != null && context.TryGet(out _player)) _start = _player.Jumps;
    }
    public override bool IsCompleted() => _player != null && _player.Jumps > _start;
    public override void Cleanup()     => _player = null;
}
```

2. Create one **ErccDev > Tutorial > Tutorial Step** per step and assign its condition.
3. Write the UI as a component that implements `ITutorialStepUI`:

```csharp
using UnityEngine;
using UnityEngine.UI;
using ErccDev.Foundation.Core.Tutorial;

public class TutorialPanel : MonoBehaviour, ITutorialStepUI
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Text label;

    public void Show(TutorialStep step) { label.text = step.instructionText; panel.SetActive(true); }
    public void Hide() => panel.SetActive(false);
}
```

4. Add a `TutorialRunnerBase`, and assign the steps and the UI.
5. Give it your services before it starts:

```csharp
tutorial.SetContext(new GameContext().Add<IPlayerActions>(player));
tutorial.StartTutorial();
```

With `autoStart` on, call `SetContext` from an `Awake`, because the tutorial starts in `Start`.

## Options

| Field | Effect |
|---|---|
| `autoStart` | Starts by itself |
| `stepsWaitForNextStep` | Each step waits for `NextStep()`, for example from a trigger zone |
| `tutorialMover` | Object shown while the tutorial runs, such as an arrow |
| `disableOnEnd`, `endDisableDelay` | Disables the runner after the end |
| `saveKey` | File that records that the player finished or skipped it. Empty: it is not remembered |

## Skipping

`SkipTutorial()` ends the tutorial. `NextStep()` skips the current step, unless `stepsWaitForNextStep` is on: then it only starts the next one.

Neither does anything on a step that is not `skippable`. Use `CanSkip` to show or hide your skip button.

## React when a step completes

There is no method to override for this. Compare the step around `Update`:

```csharp
using UnityEngine;
using ErccDev.Foundation.Core.Tutorial;

public class GameTutorial : TutorialRunnerBase
{
    protected override void Update()
    {
        var step = currentStep;
        base.Update();
        if (step != null && currentStep != step) Debug.Log($"Completed {step.stepId}");
    }
}
```

It runs after the next step has started, and misses a step asset listed twice in a row.

## Limits

- A step with no condition never completes. If it is not `skippable` either, the tutorial gets stuck.
- The end delay uses scaled time, so it stops while `Time.timeScale` is 0.
