# FoundationRoot

Starts the shared services before the rest of the scene (execution order -1000). Namespace: `ErccDev.Foundation.Core.Bootstrap`.

## Set up

Run **ErccDev > Foundation > Create Foundation Root** in the first scene and keep it on its own top-level GameObject. Each slot accepts a scene object or a prefab:

| Slot | What it does |
|---|---|
| `createEventBus` | Creates the event bus if there is none |
| `saveService` | Installs your `ISaveService`. Empty: the JSON default is used |
| `notifications` | Your `NotificationManagerBase` |
| `audioManager` | Your `AudioManagerBase` subclass |
| `loader` | An object with a `SceneLoader` |

The root survives scene loads. If another one appears, it destroys itself.

## Add a step

```csharp
using UnityEngine;
using ErccDev.Foundation.Core.Bootstrap;

public class GameRoot : FoundationRoot
{
    protected override void BootAudio()
    {
        base.BootAudio();
        Debug.Log("Audio is ready: start your own services here.");
    }
}
```

## Create it without a scene object

Save the root as `Resources/FoundationRoot.prefab` and turn on `AutoCreate` before the first scene loads:

```csharp
using UnityEngine;
using ErccDev.Foundation.Core.Bootstrap;

public static class GameBoot
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    private static void EnableRoot() => FoundationRoot.AutoCreate = true;
}
```

`AfterAssembliesLoaded` is needed: the flag is reset just before it.

## Limits

It does not start achievements, collection, tutorials or your service context. Those stay in the scenes that use them.
