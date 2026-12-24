# Getting started

This guide takes an empty project to a scene where the shared services are running and an achievement unlocks.

## 1. Install

Add the package to `Packages/manifest.json`, pinned to a release tag:

```json
"com.erccdev.foundation": "https://github.com/ercc98/Foundation.git#v2.3.0"
```

Without a tag Unity installs the `develop` branch, which can be unstable.

Install these only if you use the module:

| Module | Package | Versions |
|---|---|---|
| Loader, Splash | Addressables | 2.7.4 up to 3.0 |
| Cameras | Cinemachine | 3.1.6 up to 4.0 |
| Newtonsoft serializer for [Saving](saving.md#newtonsoft) | `com.unity.nuget.newtonsoft-json` | 3.2.1 up to 4.0 |
| Virtual joystick and the UI filter of [Input](modules/input.md#ignoring-ui) | Unity UI (`com.unity.ugui`) | 2.0.0 up to 3.0 |

Outside those ranges the module does not compile and Unity gives no warning: you only see "type not found" errors in your code.

If your scripts have their own asmdef, reference `ErccDev.Foundation`, plus `ErccDev.Foundation.Save`, `.Save.Newtonsoft`, `.Audio`, `.Tutorial`, `.Input`, `.Input.UGUI`, `.Loader`, `.Cameras` or `.Bootstrap` if you use them.

## 2. Create the root

Run **ErccDev > Foundation > Create Foundation Root** in your first scene. It adds a `FoundationRoot`, and a `SceneLoader` if the Loader module is available.

Assign only what you need. Empty slots are skipped, and saving works without assigning anything. See [FoundationRoot](modules/foundation-root.md).

## 3. Add audio and notifications

`AudioManagerBase` is abstract, so each game has a small subclass. This one also gives you global access:

```csharp
using ErccDev.Foundation.Audio;

public class GameAudio : AudioManagerBase
{
    public static GameAudio Instance { get; private set; }

    protected override void Awake()
    {
        base.Awake();                              // destroys this object if a manager already exists
        if (Instance == null) Instance = this;
    }
}
```

Put it on its own top-level GameObject with its sources, sound groups and mixer ([Audio](modules/audio.md)), and assign it to the root.

For toasts, add a `NotificationManagerBase` to another top-level GameObject, assign it to the root, and write a view ([Notifications](modules/notifications.md)).

## 4. Connect your game to conditions and rewards

Achievement conditions and rewards reach your systems through an `IServiceContext`. The inspector slots take a `MonoBehaviour`, and the package does not include one, so every game writes this adapter:

```csharp
using UnityEngine;
using ErccDev.Foundation.Core.Services;

public interface IWallet { void Add(int amount); }

[DefaultExecutionOrder(-900)]   // after FoundationRoot (-1000), before the managers
public class GameContextProvider : MonoBehaviour, IServiceContext
{
    [SerializeField] private MonoBehaviour wallet;   // implements IWallet

    private readonly GameContext _context = new();

    private void Awake()
    {
        if (wallet is IWallet w) _context.Add<IWallet>(w);
    }

    public bool TryGet<T>(out T service) where T : class => _context.TryGet(out service);
    public T    Get<T>()                 where T : class => _context.Get<T>();
}
```

The execution order matters: managers hand the context to their conditions in `Awake`.

## 5. Add an achievement

1. Create **ErccDev > Achievements > Conditions > Event Count**. Set `eventName` to `enemyKilled` and `target` to `10`.
2. Create **ErccDev > Achievements > Achievement**. Give it a unique `achievementId`, a title and the condition.
3. Add an `AchievementManagerBase` to the scene. Add the achievement to its list, assign `GameContextProvider` as the context provider and turn on **autoEvaluate**.
4. Trigger the event from your game:

```csharp
EventBus.Trigger("enemyKilled");
```

At the tenth event the achievement unlocks, its rewards are granted and the progress is saved.

To show a toast, add an `AchievementNotificationSource` and assign the manager to it.

## 6. Check it

- Run **ErccDev > Foundation > Validate Catalogs and Achievements** to find duplicate ids.
- Read [Saving](saving.md) before your first public build. Renaming some assets or classes later loses player data.

For a scene that is already wired, import the **Quick Start** sample from the Package Manager.
