# Session and pause

## Game session

`GameSessionController` tracks one run: start, end and restart. Namespace: `ErccDev.Foundation.Core.Gameplay`.

```csharp
using ErccDev.Foundation.Core.Gameplay;

public class RunController : GameSessionController
{
    public int Score { get; private set; }

    protected override void ResetSessionState() => Score = 0;
    protected override void OnSessionEnded()    { /* show the results screen */ }
}
```

Call `StartSession()`, `EndSession()` and `RestartSession()`. Other systems listen to `SessionStarted`, `SessionEnded` and `SessionRestarted`.

Restarting an active session raises `SessionEnded` and then `SessionRestarted`, but not `SessionStarted`. Keep it in mind if you show ads or save results in `SessionEnded`.

## Pause

`PauseService` holds the paused state and tells listeners when it changes. Namespace: `ErccDev.Foundation.Core.Pause`. It is a plain class: create one and share it, for example through your [service context](services-and-rewards.md).

It does not stop time by itself. Your game decides what pausing means:

```csharp
var pause = new PauseService();
pause.Changed += (paused, reason) => Time.timeScale = paused ? 0f : 1f;

pause.Pause("Menu");
pause.Resume("Menu");
```

With Unity UI there is a ready pause screen: the `Pause` prefab, whose `PauseScreen.Bind(pauseService, navigator)` follows the service both ways. See [UI](ui.md#ready-screens).

## Limits

Pause is on or off, and the reason is only informative. If a menu and an ad both pause the game, the first `Resume` unpauses it. Count the requests yourself if they can overlap.
