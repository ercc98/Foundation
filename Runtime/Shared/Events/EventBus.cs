using System;
using System.Collections.Generic;
using UnityEngine;

namespace ErccDev.Foundation.Core.Events
{
    /// <summary>
    /// Lightweight event hub:
    ///   EventBus.StartListening("addCoins", OnAddCoins)
    ///   EventBus.Trigger("addCoins", new() { ["amount"]=1 });
    ///   EventBus.StopListening("addCoins", OnAddCoins)
    ///
    /// Lives as a single DontDestroyOnLoad GameObject. If none exists in the scene, the first
    /// StartListening creates one, so listeners registered before any Awake are never lost.
    /// A failing listener is logged and does not stop the rest.
    /// </summary>
    public class EventBus : MonoBehaviour
    {
        private static EventBus _instance;
        public static EventBus Instance => _instance;

        private readonly Dictionary<string, Action<Dictionary<string, object>>> _map
            = new(StringComparer.Ordinal);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                // Often the scene bus waking after a lazy one: only remove the whole object if it is just the bus.
                if (GetComponents<Component>().Length > 2) Destroy(this);
                else Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        // ---------- Static API ----------
        public static void StartListening(string eventName, Action<Dictionary<string, object>> listener)
        {
            if (listener == null || !EnsureInstance()) return;

            if (_instance._map.TryGetValue(eventName, out var chain))
                _instance._map[eventName] = chain + listener;
            else
                _instance._map[eventName] = listener;
        }

        public static void StopListening(string eventName, Action<Dictionary<string, object>> listener)
        {
            if (_instance == null || listener == null) return;

            if (_instance._map.TryGetValue(eventName, out var chain))
            {
                chain -= listener;
                if (chain == null) _instance._map.Remove(eventName);
                else _instance._map[eventName] = chain;
            }
        }

        public static void Trigger(string eventName, Dictionary<string, object> payload = null)
        {
            if (_instance == null) return;
            if (!_instance._map.TryGetValue(eventName, out var chain) || chain == null) return;

            // Delegates are immutable: this snapshot is safe against (un)subscribes made by a listener.
            foreach (var listener in chain.GetInvocationList())
            {
                try { ((Action<Dictionary<string, object>>)listener).Invoke(payload); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        // ---------- Helpers ----------
        private static bool EnsureInstance()
        {
            if (_instance != null) return true;
            if (!Application.isPlaying) return false;   // DontDestroyOnLoad needs play mode

            var go = new GameObject("EventBus");
            go.AddComponent<EventBus>();                // Awake registers it as the singleton
            return _instance != null;
        }
    }
}
