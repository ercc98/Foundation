using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ErccDev.Foundation.Core.Notifications;
using ErccDev.Foundation.UI.UGUI;

namespace ErccDev.Foundation.UI.Screens
{
    /// <summary>
    /// A themed toast that never blocks touches. It waits in scaled time like <see cref="NotificationManagerBase"/>,
    /// so a toast stays while the game is paused. The panel is a child: this object stays active to keep listening.
    /// Colours come from the themed components of its parts, and the safe area from the rect the prefab sits in.
    /// </summary>
    [AddComponentMenu("ErccDev/UI/Toast View")]
    [RequireComponent(typeof(CanvasGroup))]
    public class UiToastView : NotificationViewBase
    {
        [Header("Parts (optional)")]
        [SerializeField] internal GameObject panel;
        [SerializeField] internal TMP_Text title, message;
        [SerializeField] internal Image icon;

        private Coroutine _wait;

        protected override void OnEnable()
        {
            var group = GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable   = false;
            Hide();
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Hide();
        }

        protected override void Show(NotificationData data)
        {
            if (title) title.text = data.Title;
            if (message)
            {
                message.text = data.Message;
                message.gameObject.SetActive(!string.IsNullOrEmpty(data.Message));
            }
            if (icon)
            {
                icon.sprite = data.Icon;
                icon.gameObject.SetActive(data.Icon);
            }

            Hide();
            if (!isActiveAndEnabled || data.Duration <= 0f) return;

            Enter();
            _wait = StartCoroutine(HideAfter(data.Duration));
        }

        protected override void Hide()
        {
            if (_wait != null) StopCoroutine(_wait);
            _wait = null;
            if (panel) panel.SetActive(false);
        }

        private void Enter()
        {
            if (!panel) return;
            panel.SetActive(true);
            var motion = UiMotion.Of(UiThemeLink.ThemeOf(this));
            foreach (var entrance in panel.GetComponentsInChildren<UiEntrance>()) entrance.Play(motion);
        }

        private IEnumerator HideAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            _wait = null;
            Hide();
        }
    }
}
