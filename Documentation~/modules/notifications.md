# Notifications

A queue that shows one in-game toast at a time. Namespace: `ErccDev.Foundation.Core.Notifications`.

This module is for toasts inside the game, not for operating system notifications.

## Set up

1. Add a `NotificationManagerBase` to its own top-level GameObject and assign it to `FoundationRoot`.
2. Write a view. The package includes no visuals:

```csharp
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using ErccDev.Foundation.Core.Notifications;

public class ToastView : NotificationViewBase
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Text title;
    [SerializeField] private Text message;

    protected override void Show(NotificationData data)
    {
        title.text   = data.Title;
        message.text = data.Message;
        panel.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(HideAfter(data.Duration));
    }

    protected override void Hide() => panel.SetActive(false);

    private IEnumerator HideAfter(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        Hide();
    }
}
```

The view must stay active to receive toasts, so show and hide a child panel instead of the view's own object.

With Unity UI there is a ready view: the `Toast` prefab (**GameObject > ErccDev > UI**), a `UiToastView` that never blocks touches. Put it on a canvas, with a `NotificationManagerBase` in the game.

## Push a toast

```csharp
NotificationService.Notify("Coins", "+50", category: NotificationCategory.Reward);
```

You can also set an icon and a duration (2.5 seconds by default). Use the category to choose a colour or sound in the view.

## From other modules

Add `AchievementNotificationSource` or `CollectionNotificationSource` and assign the matching manager.

## Limits

- The manager never calls `Hide()`. Your view hides itself, as above.
- The queue uses scaled time, so it stops while `Time.timeScale` is 0.
- The manager survives scene loads and does not detect duplicates. Put it in a scene that loads once, or use a prefab in `FoundationRoot`.
- With no manager, toasts reach the views immediately, without a queue.
