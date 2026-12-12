# Input

Components that turn Input System actions into gestures and gamepad state. Each one takes a settings asset. Namespace: `ErccDev.Foundation.Input`.

| Component | Reads | Interfaces | Settings asset |
|---|---|---|---|
| `SwipeInputSystem` | Swipes and taps | `ISwipeInput`, `ITouchInput` | Swipe Input Config |
| `SteeringTouchInputSystem` | Continuous steering in two axes | `IHorizontalTouchInput`, `IVerticalTouchInput`, `ITouchInput` | Steering Touch Input Config |
| `PinchInputSystem` | Two-finger pinch | `IPinchInput` | Pinch Input Config |
| `GamepadInputSystem` | Sticks, buttons, triggers and D-pad | `IGamepadSticksInput`, `IGamepadButtonsInput`, `IGamepadTriggersInput`, `IGamepadDpadInput` | Gamepad Input Config |

Make your code depend on the interface, not on the component. That lets you test it and change the device.

## Set up

1. Create the settings from **ErccDev > Input**.
2. Assign its actions. For swipe and steering, bind `pointerPosition` to `<Pointer>/position` and `pointerPress` to `<Pointer>/press`. Pinch needs no actions.
3. Add the component and assign the settings.

```csharp
using UnityEngine;
using ErccDev.Foundation.Input.Swipe;

public class LaneChanger : MonoBehaviour
{
    [SerializeField] private SwipeInputSystem swipe;
    private ISwipeInput _swipe;

    private void Awake()     => _swipe = swipe;
    private void OnEnable()  { _swipe.SwipeLeft += MoveLeft; _swipe.SwipeRight += MoveRight; }
    private void OnDisable() { _swipe.SwipeLeft -= MoveLeft; _swipe.SwipeRight -= MoveRight; }

    private void MoveLeft()  { }
    private void MoveRight() { }
}
```

## Swipe

Raised when the finger is lifted. `minSwipePixels`, `tapMaxPixels` and `tapMaxTime` set the limits. Distances adapt to the screen density.

## Steering

`SteeringX` and `SteeringY` go from -1 to 1, and are 0 when there is no touch.

- **Absolute** (`useAbsoluteScreenPosition` on): depends on how far the finger is from the centre of the screen.
- **Relative** (off): depends on how far it has moved since the touch began.

For discrete changes use events such as `MovedLeft` and `ReturnedToCenterX`.

## Pinch

`Scale` is 1 when the pinch begins, higher when the fingers move apart and lower when they move closer:

```csharp
camera.orthographicSize = startSize / pinch.Scale;
```

It only works with a touchscreen.

## Gamepad

Buttons are named by position (`South`, `East`, `West`, `North`), so the same code works on any controller. Sticks and triggers apply the dead zones from the settings. `IsConnected` tells you whether a gamepad is present.

## Limits

Each component enables and disables its actions. If two components share an action, disabling one also stops the other. Use separate actions when they are not active at the same time.

## Known issues in 2.0.0

- **Swipe:** the starting point can be out of date, so the first tap can be read as a swipe. Steering does not have this problem.
- **Swipe and steering:** if you disable the component during a touch, `IsTouching` stays `true` and `EndTouch` is not raised. Disable it after the touch ends.
