# Input

Components that turn Input System actions and touches into gestures, plus gamepad state and an on-screen joystick. Each one takes a settings asset. Namespace: `ErccDev.Foundation.Input`.

| Component | Reads | Interfaces | Settings asset |
|---|---|---|---|
| `SwipeInputSystem` | Swipes and taps | `ISwipeInput`, `ISwipeDataInput`, `ITouchInput` | Swipe Input Config |
| `SteeringTouchInputSystem` | Continuous steering in two axes | `IHorizontalTouchInput`, `IVerticalTouchInput`, `ITouchInput` | Steering Touch Input Config |
| `TapInputSystem` | Taps, double taps and long presses | `ITapInput`, `ILongPressInput`, `ITouchInput` | Tap Input Config |
| `PanInputSystem` | One-finger drag, with flick | `IPanInput` | Pan Input Config |
| `PinchInputSystem` | Two-finger pinch | `IPinchInput` | Pinch Input Config |
| `TwistInputSystem` | Two-finger rotation | `ITwistInput` | Twist Input Config |
| `VirtualJoystick` (needs uGUI) | On-screen joystick | `IVirtualJoystickInput` | Virtual Joystick Config |
| `GamepadInputSystem` | Sticks, buttons, triggers and D-pad | `IGamepadSticksInput`, `IGamepadButtonsInput`, `IGamepadTriggersInput`, `IGamepadDpadInput` | Gamepad Input Config |

Make your code depend on the interface, not on the component. That lets you test it and change the device.

## Assembly

Input is its own assembly, `ErccDev.Foundation.Input`. It depends only on the Input System and on nothing else in Foundation. `ErccDev.Foundation.Input.UGUI` adds the virtual joystick and the uGUI filter. It compiles only with uGUI (`com.unity.ugui` 2.0.0 up to 3.0) installed.

If your scripts have their own asmdef, reference the assemblies you use. See the [migration guide](../../MIGRATION.md). Scripts in `Assembly-CSharp` need nothing.

To write your own module, derive from `InputModule<TConfig>`. It keeps its original namespace, `ErccDev.Foundation.Core.Input`.

## Set up

1. Create the settings from **ErccDev > Input**.
2. Assign its actions. For swipe, steering, tap and pan, bind `pointerPosition` to `<Pointer>/position` and `pointerPress` to `<Pointer>/press`. Pinch, twist and the joystick need no actions.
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

Distances in the settings adapt to the screen density. Positions, deltas and speeds in the events are raw screen pixels.

Disabling a component in the middle of a gesture ends it: you get `EndTouch`, `PinchEnded`, `PanEnded` and so on, but never a tap or a swipe.

## Swipe

Raised when the finger is lifted. `minSwipePixels`, `tapMaxPixels` and `tapMaxTime` set the limits. Two more are off (0) by default:

- `maxSwipeTime`: a drag that takes longer is not a swipe.
- `minSwipeSpeed`: a slower drag is not a swipe.

`Swiped` is one event for the four directions, with the details. It fires right after the directional event:

```csharp
ISwipeDataInput swipes = swipeSystem;
swipes.Swiped += s => Debug.Log($"{s.Direction} in {s.Duration} s at {s.Speed} px/s");
```

## Steering

`SteeringX` and `SteeringY` go from -1 to 1, and are 0 when there is no touch.

- **Absolute** (`useAbsoluteScreenPosition` on): depends on how far the finger is from the centre of the screen.
- **Relative** (off): depends on how far it has moved since the touch began.

For discrete changes use events such as `MovedLeft` and `ReturnedToCenterX`.

## Tap and long press

`Tapped`, `DoubleTapped`, `LongPressStarted` and `LongPressEnded` give the screen position. A long press never also counts as a tap. Moving more than `longPressMaxPixels` before it starts cancels it.

`waitForDoubleTap` decides what a double tap raises:

| `waitForDoubleTap` | One tap | Two quick taps |
|---|---|---|
| Off (default) | `Tapped` at once | `Tapped`, then `Tapped` and `DoubleTapped` |
| On | `Tapped` after `doubleTapMaxDelay` | Only `DoubleTapped` |

Turn it on when one tap and two taps do different things. `HoldProgress` goes from 0 to 1 while the finger is held, for a radial fill.

`SwipeInputSystem.Tap` still works. Use it when you only need a tap next to the swipes.

## Pan and flick

The pan starts when the finger moves `startThresholdPixels` away, so a tap does not pan. `Panned` gives the movement of each step, and the steps add up to `TotalDelta`.

`PanEnded` gives the release velocity, averaged over the last `velocityWindow` seconds. `Flicked` follows it when the release is faster than `flickMinSpeed`:

```csharp
pan.Panned  += delta    => map.Move(delta);
pan.Flicked += velocity => map.Throw(velocity);
```

## Pinch

`Scale` is 1 when the pinch begins, higher when the fingers move apart and lower when they move closer:

```csharp
camera.orthographicSize = startSize / pinch.Scale;
```

`DeltaPixels` is the change since the last `PinchedIn` or `PinchedOut`. The same two fingers are followed until one lifts. If two others remain, the pinch ends and a new one starts, so `Scale` goes back to 1 instead of jumping.

## Twist

`Angle` is the rotation since the twist began, in degrees. It is positive counter-clockwise and can go past 180. `Twisted` gives the change since the last event, once it passes `twistThresholdDegrees`:

```csharp
twist.Twisted += degrees => piece.Rotate(0f, 0f, degrees);
```

Pinch and twist can work at the same time on the same fingers.

## Mouse simulation

Without a touchscreen, hold **left Alt** and the left mouse button, then drag. A second finger mirrors the cursor around the point where you pressed. Moving away pinches out, moving back pinches in, and circling twists.

`mouseSimulation` in the pinch and twist settings is `EditorOnly` by default. `Always` also works in builds, and `Off` disables it. `simulationModifier` changes the key.

## Virtual joystick

`VirtualJoystick` goes on a uGUI object:

1. Create a UI Image that covers the touch zone and add `VirtualJoystick` to it. The scene needs an EventSystem.
2. Add two child Images, the base and the knob, and assign them to `background` and `handle`.
3. Assign a Virtual Joystick Config.

| `mode` | Behaviour |
|---|---|
| `Fixed` | Stays where you placed it |
| `Floating` | Moves to where the finger lands |
| `Dynamic` | Like `Floating`, and follows the finger past the radius |

`Value` goes from -1 to 1 with a radial dead zone, the same as a gamepad stick. `axes` limits it to one axis and `snapToEightDirections` rounds the direction.

To feed a virtual gamepad instead of a C# interface, use the Input System's `OnScreenStick`.

## Gamepad

Buttons are named by position (`South`, `East`, `West`, `North`), so the same code works on any controller. Sticks and triggers apply the dead zones from the settings. `IsConnected` tells you whether a gamepad is present.

Disabling the component releases what was held: you get `ButtonReleased`, and the sticks and triggers go back to 0.

## Ignoring UI

Turn on `ignorePressOverUI` in a touch settings asset to ignore the touches that start over UI. Only the start counts: the whole touch is ignored until it is released. It is off by default.

With uGUI installed it works on its own, through the EventSystem. Every raycaster counts, so a `PhysicsRaycaster` in the scene also makes its colliders count as UI.

For anything else, set your own filter:

```csharp
using ErccDev.Foundation.Input.UI;

PointerUIFilter.SetDefault(new MyFilter());   // implements IPointerUIFilter.IsOverUI(Vector2)
```

Set it from `AfterAssembliesLoaded` or later. Entering Play mode resets it at `SubsystemRegistration`.

## Shared actions

Several components can use the same actions. An action is disabled only when the last component that uses it is disabled, and never if your game had already enabled it.

A component enabled while a shared action is already held does not see that press. It starts with the next one.

If your game also enables or disables those actions itself:

- **Enable them before the components.** An action you enable after a component already did is still disabled with the last component, because the Input System does not report the second `Enable()`.
- **To pause input, disable the components, not the action.** If you disable the action, the next component that uses it enables it again, for all of them.

## Fixed in 2.2.0

- **Swipe:** the starting point could be out of date, so the first tap could be read as a swipe.
- **Swipe and steering:** disabling the component during a touch left `IsTouching` on `true` and did not raise `EndTouch`.
- **All:** disabling a component stopped the others that shared its actions. Changing the settings at runtime left the previous actions connected.
- **Pinch:** it jumped when a third finger touched and one of the first two lifted. Disabling the component left `IsPinching` on `true`.
