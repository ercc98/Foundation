# Animations

Two components that you call from Animation Events. Namespace: `ErccDev.Foundation.Core.Animations`.

## AnimationEndNotifier

Tells listeners that a clip has ended.

1. Add it to the same GameObject as the `Animator`.
2. Add an Animation Event at the end of the clip that calls `AE_End`, or `AE_EndDelay` with a delay in seconds.
3. Listen in the inspector (`onEnded`) or in code:

```csharp
notifier.Ended += () => Debug.Log("Animation finished");
```

Turn on `autoDisableOnEnd` to disable the object afterwards. `TriggerEnd()` raises the same event from code.

## AnimationEventDisable

Disables its GameObject from a clip with `AE_DisableSelf` or `AE_DisableSelfDelay`, or from code with `DisableSelf()`.

## Limits

- The delays use scaled time, so they stop while `Time.timeScale` is 0.
- If the object is disabled during a delay, the delay is cancelled.
