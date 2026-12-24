# Tutorial

Plays a sequence of steps, each with a text, an optional animation name and a condition that completes it. Namespace: `ErccDev.Foundation.Core.Tutorial`.

It is its own assembly, `ErccDev.Foundation.Tutorial`. If your scripts have their own asmdef, add it to the references, and `ErccDev.Foundation.Shared` if they use `IServiceContext`, `GameContext` or `EventBus`. The ready UI is in `ErccDev.Foundation.Tutorial.UGUI`, which compiles only with Unity UI.

For a working guided step with no code, see the [tutorial quick start](../tutorial-quick-start.md).

## Set up

1. Pick a [built-in condition](#built-in-conditions), or write one for what the player must do:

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
3. Use the [ready overlay](#ready-overlay), or write the UI as a component that implements `ITutorialStepUI`:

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

## Ready overlay

`Tutorial.UGUI` ships the overlay and a prefab with a runner already wired (**GameObject > ErccDev > Tutorial > Tutorial**). Namespace: `ErccDev.Foundation.Core.Tutorial.UGUI`.

| Type | Role |
|---|---|
| `TutorialOverlay` | The `ITutorialStepUI`: dims around the target, with a pulsing frame, a hand and a text bubble |
| `TutorialTarget` | Marks a UI element or a world object with an id. `Tapped`, `Find(id)`, `Changed`, `TryGetScreenRect` |
| `TargetTappedCondition` | Completes when the target is tapped |

A step has three fields for it, all off by default: `targetId`, `handMotion` and `textKey`.

- Taps pass through the hole and are blocked elsewhere (`blockOutsideTaps`).
- A step without a target dims and blocks nothing. So does one whose target is not there yet, is off screen or was destroyed; a warning is logged after 5 seconds. A target clipped by a mask but still on screen is highlighted where it is, so scroll to it first.
- With a `Button` on the target, a tap is its `onClick`: keyboard and gamepad submit count, a disabled button does not. Otherwise it is a press that starts and ends inside the target's screen rect.
- The skip button shows on a `skippable` step and calls `NextStep()`. It is hidden with `stepsWaitForNextStep`, where `NextStep()` does not skip. Assign `skipAllButton` for one that calls `SkipTutorial()`.
- The newest enabled target with an id wins.

`TutorialText.Get(step)` returns the text to show: `textKey` through the provider set with `TutorialText.SetProvider`, else `instructionText`. Your own UI can use it too, and listen to `TutorialText.Changed`.

## Options

| Field | Effect |
|---|---|
| `autoStart` | Starts by itself |
| `stepsWaitForNextStep` | Each step waits for `NextStep()`, for example from a trigger zone |
| `tutorialMover` | Object shown while the tutorial runs, such as an arrow |
| `disableOnEnd`, `endDisableDelay` | Disables the runner after the end |
| `saveKey` | File that records that the player finished or skipped it. Empty: it is not remembered |
| `resumeFromSavedStep` | With a save key, continues an unfinished tutorial. See [Resume](#resume) |
| `cloneConditions` | Runs each step on a copy of its condition. See [Shared condition assets](#shared-condition-assets) |
| `tutorialId` | Id sent with the EventBus events. Empty: the save key |

## Skipping

`SkipTutorial()` ends the tutorial. `NextStep()` skips the current step, unless `stepsWaitForNextStep` is on: then it only starts the next one.

Neither does anything on a step that is not `skippable`. Use `CanSkip` to show or hide your skip button.

## Built-in conditions

Create them from **ErccDev > Tutorial > Conditions**. Namespace: `ErccDev.Foundation.Core.Tutorial.Conditions`.

| Condition | Completes when |
|---|---|
| `EventBusCondition` | The event `eventName` was raised `count` times. With `payloadId`, only events with that `FoundationEvents.PayloadId` count |
| `InputActionCondition` | The action was performed `count` times. The action must be enabled by your game or an input component. With `enableIfDisabled` (off by default), the condition enables it during the step and disables it afterwards |
| `TimerCondition` | `seconds` have passed. `unscaledTime` keeps counting while the game is paused |

They count only while their step is active.

**A step that waits for a button:** add a `TutorialSignal` to the button, give it an `eventName`, and call its `Raise()` from `onClick`. Complete the step with an `EventBusCondition` that has the same `eventName`. Several buttons can share one event if each has its own `payloadId`.

## Events

`TutorialRunnerBase` implements `ITutorialEvents`. Each event is also raised on the [EventBus](events.md), for code that has no reference to the runner:

| C# event | `FoundationEvents` name | Payload | When |
|---|---|---|---|
| `Started` | `TutorialStarted` | `PayloadId`: tutorial id | It is running and no step has started |
| `StepStarted` | `TutorialStepStarted` | `PayloadId`: step id | The step's UI is shown |
| `StepCompleted` | `TutorialStepCompleted` | `PayloadId`: step id | Its condition completed. Its UI is hidden and the next step has not started |
| `StepSkipped` | `TutorialStepSkipped` | `PayloadId`: step id | `NextStep()` skipped it, or `SkipTutorial()` ended on it. Its UI is still shown |
| `Ended` | `TutorialEnded` | `PayloadId`: tutorial id, `PayloadSkipped`: bool | Right before `OnTutorialEnded` |

```csharp
tutorial.StepCompleted += step   => analytics.Log("tutorial_step", step.stepId);
tutorial.Ended         += reason => { if (reason == TutorialEndReason.Completed) GiveReward(); };
```

`Ended` and `LastEndReason` say `Skipped` only if `SkipTutorial()` ended it. A tutorial whose steps were all skipped one by one with `NextStep()` ends as `Completed`.

A listener can call `SkipTutorial()`. In `StepCompleted` and `StepSkipped` the step is already ending, so `NextStep()` does nothing there, also with `stepsWaitForNextStep`: call it after the event.

The EventBus event is raised just before the C# one. If an EventBus listener skips the step or the tutorial from `TutorialStepStarted` or `TutorialStarted`, the C# event that no longer applies is not raised. To control the runner from a listener, prefer the C# events. If a listener, the UI or a condition throws while a step ends, the error is logged and the tutorial continues.

## Resume

With `saveKey` and `resumeFromSavedStep`, an unfinished tutorial continues from the step after the last one completed or skipped.

The step is found by its `stepId`, so you can reorder the list between versions. Give each step a unique id: without one, only its position is used. If the step no longer exists, the tutorial starts from the first one and logs a warning. Override `ResolveResumeIndex` to change this.

To play it again from the start, call `ResetProgress()` on the runner. Without a runner, for example in a menu, use the save key:

```csharp
replayButton.SetActive(TutorialProgressStore.IsCompleted("intro"));
TutorialProgressStore.Reset("intro");
```

## Shared condition assets

A condition is an asset that keeps its count while the step runs. If two runners use the same asset at once, one changes the progress of the other.

Turn on `cloneConditions` to give each step its own copy. It is off only to keep the behavior of earlier versions, so turn it on in new games. With it on, the asset in the project is not the one running: use `CurrentCondition` to reach it.

## Limits

- A step with no condition never completes. If it is not `skippable` either, the tutorial gets stuck.
- With `enableIfDisabled` on, `InputActionCondition` disables the action it enabled, even if an input component, script or runner started using it during the step. Turn it on only for actions nothing else uses.
- An action of type Value is performed every time its value changes, so use a Button action with `count`.
- The end delay uses scaled time, so it stops while `Time.timeScale` is 0.
