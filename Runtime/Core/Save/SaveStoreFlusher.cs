using UnityEngine;

namespace ErccDev.Foundation.Core.Save
{
    /// <summary>
    /// Flushes SaveStore on pause, on quit and every SaveStore.AutoFlushInterval. SaveStore creates it; do not add it yourself.
    /// Its execution order is late so that values set in the pause and quit messages of other components are more likely included;
    /// values set in OnDisable or OnDestroy while quitting are not, so call SaveStore.Flush there.
    /// </summary>
    [AddComponentMenu("")]
    [DefaultExecutionOrder(32000)]
    public sealed class SaveStoreFlusher : MonoBehaviour
    {
        private static SaveStoreFlusher _instance;

        private float _elapsed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;

        internal static void Ensure()
        {
            if (_instance || !Application.isPlaying) return;

            var go = new GameObject(nameof(SaveStoreFlusher)) { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<SaveStoreFlusher>();
        }

        private void Update()
        {
            float interval = SaveStore.AutoFlushInterval;
            _elapsed = interval > 0f ? _elapsed + Time.unscaledDeltaTime : 0f;
            if (interval <= 0f || _elapsed < interval) return;

            _elapsed = 0f;
            SaveStore.FlushAll();
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause) SaveStore.FlushAll();
        }

        private void OnApplicationQuit() => SaveStore.FlushAll();
    }
}
