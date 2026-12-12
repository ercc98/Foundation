# Splash

Plays a logo video and then loads the next scene. Needs Addressables, because it uses the [Loader](loader.md). Assembly and namespace: `ErccDev.Foundation.Bootstrap`.

## Set up

```csharp
using ErccDev.Foundation.Bootstrap;

public class LogoScreen : SplashScreenControllerBase { }
```

1. Add it to an object in your first scene. A `VideoPlayer` is added with it.
2. Assign the video to the `VideoPlayer` and choose how it is drawn, for example on the camera.
3. Write the next scene in `nextSceneName` and add that scene to the build.

With no video it waits for `minDisplaySeconds` and continues.

## Options

| Field | Effect |
|---|---|
| `minDisplaySeconds` | Minimum time on screen, even if the player skips |
| `skipAction` | Your action to skip the video |
| `createDefaultSkipAction` | With no action assigned, skips with space, Start, click or touch |
| `preferSceneLoader` | Uses `SceneLoader` if there is one, otherwise `SceneManager` |

If the video fails, a warning is logged and the next scene loads anyway.

Override `LoadNow()` to do something else at the end, such as loading an Addressable scene.

## Limits

`waitForFirstFrame` currently has no visible effect.
