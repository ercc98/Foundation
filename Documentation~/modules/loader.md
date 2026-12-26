# Loader

Loads scenes from the build or from Addressables, with events for a loading screen. Needs Addressables 2.7.4 up to 3.0. Assembly and namespace: `ErccDev.Foundation.Loader`.

## Set up

**ErccDev > Foundation > Create Foundation Root** adds a `SceneLoader` for you. You can also add the component to a top-level GameObject. There is one per project and it survives scene loads.

```csharp
SceneLoader.Instance.LoadSceneAsync("Level1");
SceneLoader.Instance.LoadSceneAsync("Level1_Lighting", additive: true);
SceneLoader.Instance.UnloadSceneAsync("Level1_Lighting");
SceneLoader.Instance.ReloadActiveSceneAsync();
```

The same methods accept an `AssetReference` for Addressable scenes.

## Loading screen

```csharp
using UnityEngine;
using UnityEngine.UI;
using ErccDev.Foundation.Loader;

public class LoadingScreen : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Slider bar;
    private ISceneLoadEvents _events;

    private void Start()
    {
        _events = SceneLoader.Instance;
        _events.LoadStarted   += Open;
        _events.Progress      += SetProgress;
        _events.LoadCompleted += Close;
    }

    private void OnDestroy()
    {
        if (_events == null) return;
        _events.LoadStarted   -= Open;
        _events.Progress      -= SetProgress;
        _events.LoadCompleted -= Close;
    }

    private void Open()  { bar.value = 0f; panel.SetActive(true); }
    private void Close() => panel.SetActive(false);
    private void SetProgress(float value) => bar.value = value;
}
```

Keep the loading screen in an object that survives the load. `LoadCompleted` is also raised if the load fails, so the screen never gets stuck; check the result with `IsSceneLoaded`.

## Curtain

`CurtainSceneLoader` (assembly and namespace `ErccDev.Foundation.Loader.UGUI`, needs Unity UI too) is a `SceneLoader` that covers the screen before the load and uncovers it after. Use it in place of `SceneLoader`: put the `CurtainSceneLoader` prefab (**GameObject > ErccDev > UI**) in the first scene. It takes the curtain of the project's theme, or a growing circle without one; `curtainOverride` names another. While it covers, other requests are ignored with a warning; touches are blocked, and no `ScreenNavigator` or `UiCarousel` reads keys until the curtain starts to open. Additive loads have no curtain.

The prefab is in `Runtime/Loader/UGUI/Prefabs`. Unity cannot leave it out of an install: without Addressables the file is still there with a missing script, and the menu entry is hidden.

## Limits

While a scene is loading, other load requests are ignored with a warning. Check `IsLoading` first.

## Known issues in 2.9.0

- **Reload after an additive load:** `ReloadActiveSceneAsync` reloads the last Addressable scene you loaded, even if it was additive. If you load scenes additively, load the one you want by name or reference instead.
- **Reload of an Addressable scene:** the scene is unloaded first, which fails if it is the only one loaded. Load it again with `LoadSceneAsync`.
