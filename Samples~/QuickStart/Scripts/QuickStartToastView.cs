using UnityEngine;
using ErccDev.Foundation.Core.Notifications;

namespace ErccDev.Foundation.Samples.QuickStart
{
    /// <summary>Minimal toast view: draws the current notification with IMGUI. A real game binds its own UI prefab.</summary>
    public class QuickStartToastView : NotificationViewBase
    {
        private NotificationData _current;
        private float _until;

        protected override void Show(NotificationData data) { _current = data; _until = Time.unscaledTime + data.Duration; }

        private void OnGUI()
        {
            if (Time.unscaledTime > _until) return;
            GUI.Box(new Rect(Screen.width - 340, 20, 320, 70), $"{_current.Title}\n{_current.Message}");
        }
    }
}
