using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ErccDev.Foundation.Core.Events;

namespace ErccDev.Foundation.Core.Notifications
{
    /// <summary>
    /// Generic notification engine: queues toasts and surfaces them one at a time, honoring
    /// each one's Duration. Knows nothing about what produced them — sources push data in,
    /// views subscribe to <see cref="OnNotification"/> and draw. Registers itself as the
    /// <see cref="NotificationService"/> default so game code can push from anywhere.
    /// Subclass to add custom queuing rules, analytics, sounds, etc.
    /// </summary>
    public class NotificationManagerBase : MonoBehaviour, INotificationService
    {
        [Header("Setup")]
        [Tooltip("Keep the manager alive across scene loads.")]
        [SerializeField] protected bool persistAcrossScenes = true;

        protected readonly Queue<NotificationData> _queue = new();
        protected bool _showing;
        private Coroutine _delay;

        public event Action<NotificationData> OnNotification;

        // ---------- Lifecycle ----------

        protected virtual void Awake()
        {
            if (persistAcrossScenes)
                DontDestroyOnLoad(gameObject);
        }

        /// <summary>Registers as the default service and resumes the queue. Overrides must call <c>base.OnEnable()</c>.</summary>
        protected virtual void OnEnable()
        {
            NotificationService.SetDefault(this);

            // Coroutines stop on disable: resume the pump so a mid-toast disable can't freeze the queue.
            _showing = false;
            if (_queue.Count > 0) ShowNext();
        }

        /// <summary>Unregisters from the facade. Overrides must call <c>base.OnDisable()</c>, or <c>ClearDefault</c> never runs.</summary>
        protected virtual void OnDisable()
        {
            NotificationService.ClearDefault(this);

            // Disabling only the component doesn't stop its coroutines: cancel the delay so OnEnable can't start a second pump.
            if (_delay != null) StopCoroutine(_delay);
            _delay   = null;
            _showing = false;
        }

        // ---------- INotificationService ----------

        public virtual void Notify(in NotificationData data)
        {
            _queue.Enqueue(data);
            if (!_showing) ShowNext();
        }

        // ---------- Queue pump ----------

        protected virtual void ShowNext()
        {
            if (_queue.Count == 0)
            {
                _showing = false;
                return;
            }

            _showing = true;
            var data = _queue.Dequeue();

            OnNotification?.Invoke(data);
            EventBus.Trigger(FoundationEvents.NotificationShown, new() { [FoundationEvents.PayloadTitle] = data.Title });

            // Active object → wait out the duration on a coroutine. Otherwise (or duration <= 0)
            // drain synchronously so order is preserved without a frame delay (handy for tests).
            if (isActiveAndEnabled && data.Duration > 0f)
                _delay = StartCoroutine(AfterDelay(data.Duration));
            else
                ShowNext();
        }

        private IEnumerator AfterDelay(float duration)
        {
            yield return new WaitForSeconds(duration);
            _delay = null;
            ShowNext();
        }
    }
}
