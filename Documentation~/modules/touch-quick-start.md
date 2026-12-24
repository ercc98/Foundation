# Touch quick start

Move a character in under a minute. No config asset, no action asset, no subclass. Unity UI must be installed.

## Move a character

1. Choose **GameObject > ErccDev > Input > Touch Controls**. You get a Canvas with a stick and two buttons inside the safe area, and an EventSystem if the scene has none.
2. Add this to your character and assign the `TouchControls` object to `input`:

```csharp
using ErccDev.Foundation.Input.UGUI;
using UnityEngine;

public class Mover : MonoBehaviour
{
    [SerializeField] TouchGamepadInput input;
    [SerializeField] float speed = 4f;

    void Update() => transform.position += (Vector3)input.Move * (speed * Time.deltaTime);
}
```

3. Press Play.

A real gamepad drives the same `Move`, and the on-screen controls hide while it is in use. In the Editor the mouse stands in for a finger. The buttons are `South` and `East`: listen to `input.ButtonPressed`. If your scripts have their own asmdef, reference `ErccDev.Foundation.Input` and `ErccDev.Foundation.Input.UGUI`.

The **Touch Controls** sample is a scene with this, draggable objects, camera pan and zoom, and haptic buttons.

## Drag an object

Add **ErccDev > Input > Touch Transform** to anything with a Renderer. One finger moves it, two fingers scale and rotate it. It needs no collider.

## Pan and zoom the camera

Add **ErccDev > Input > Camera Pan Zoom** to the camera. Set `planeNormal` to `(0, 0, 1)` for a 2D world or `(0, 1, 0)` for a top-down ground. For a perspective camera, set `minZoom` and `maxZoom` to fields of view. A drag that starts on a Touch Transform moves the object, not the camera.

## Vibrate on tap

Add `TapInputSystem`, then **ErccDev > Input > Gesture Haptics**, to the same object. For a button, wire `onPressed` to the `Play` of a **Haptic Feedback** component.

More: [Input](input.md) and [Haptics](haptics.md).
