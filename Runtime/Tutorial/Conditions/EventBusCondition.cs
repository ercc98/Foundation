using System.Collections.Generic;
using UnityEngine;
using ErccDev.Foundation.Core.Events;
using ErccDev.Foundation.Core.Services;

namespace ErccDev.Foundation.Core.Tutorial.Conditions
{
    /// <summary>
    /// Completes after an EventBus event fires a number of times while the step is active.
    /// Optionally counts only the events whose payload carries a given id.
    /// </summary>
    [CreateAssetMenu(menuName = "ErccDev/Tutorial/Conditions/Event Bus")]
    public class EventBusCondition : TutorialCondition
    {
        [Header("Trigger")]
        public string eventName;
        [Min(1)] public int count = 1;

        [Tooltip("If set, counts only events whose payload[FoundationEvents.PayloadId] equals it.")]
        public string payloadId;

        private string _listeningTo;   // the name we subscribed to, even if the field changes mid-step
        private int    _count;

        public override void Initialize(IServiceContext context)
        {
            Cleanup();   // never listen twice, whatever the asset was left like
            _count = 0;
            if (string.IsNullOrEmpty(eventName))
            {
                Debug.LogWarning($"[{GetType().Name}] '{name}' has no eventName and will never complete.", this);
                return;
            }
            _listeningTo = eventName;
            EventBus.StartListening(_listeningTo, OnEvent);
        }

        public override bool IsCompleted() => _count >= count;

        public override void Cleanup()
        {
            if (_listeningTo != null) EventBus.StopListening(_listeningTo, OnEvent);
            _listeningTo = null;
        }

        private void OnEvent(Dictionary<string, object> payload)
        {
            if (Matches(payload)) _count++;
        }

        private bool Matches(Dictionary<string, object> payload)
            => string.IsNullOrEmpty(payloadId)
               || (payload != null && payload.TryGetValue(FoundationEvents.PayloadId, out var id) && id?.ToString() == payloadId);
    }
}
