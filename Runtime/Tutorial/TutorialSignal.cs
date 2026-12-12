using System.Collections.Generic;
using UnityEngine;
using ErccDev.Foundation.Core.Events;

namespace ErccDev.Foundation.Core.Tutorial
{
    /// <summary>
    /// Raises an EventBus event from the inspector: call <see cref="Raise"/> from a Button's onClick and complete the
    /// step with an EventBusCondition. It exists because a scene object can't tell a condition it is done directly:
    /// the condition is an asset and, with cloneConditions, the asset isn't even the instance that is running.
    /// </summary>
    [AddComponentMenu("ErccDev/Tutorial/Tutorial Signal")]
    public class TutorialSignal : MonoBehaviour
    {
        [SerializeField] private string eventName;
        [Tooltip("Optional id sent in the payload, so several buttons can share one event.")]
        [SerializeField] private string payloadId;

        public void Raise()
        {
            if (string.IsNullOrEmpty(eventName))
            {
                Debug.LogWarning($"[{GetType().Name}] '{name}' has no eventName.", this);
                return;
            }
            EventBus.Trigger(eventName, string.IsNullOrEmpty(payloadId)
                ? null
                : new Dictionary<string, object> { [FoundationEvents.PayloadId] = payloadId });
        }
    }
}
