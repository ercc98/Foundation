# Rendering

`BillboardSpriteRenderer` turns a sprite to face the camera. Namespace: `ErccDev.Foundation.Rendering`.

Add it to an object with a `SpriteRenderer` and choose a mode:

| Mode | Effect | Good for |
|---|---|---|
| `Spherical` | Faces the camera on every axis | Particles, icons, health bars |
| `Cylindrical` | Rotates only around the vertical axis | Trees, characters |

It also works in the Editor, outside Play Mode.

If no camera is assigned, it looks for `Camera.main` when it is enabled. If your camera appears later, or you change it, assign `TargetCamera`.
