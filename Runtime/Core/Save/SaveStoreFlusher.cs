using UnityEngine;

namespace ErccDev.Foundation.Core.Save
{
    /// <summary>
    /// Flushes SaveStore on pause, on quit and every SaveStore.AutoFlushInterval, and finishes the background writes on pause
    /// and quit. It also keeps the play time and metadata of the selected slot. It is created at startup; do not add it yourself.
    /// Its execution order is late so that values set in the pause and quit messages of other components are more likely included;
    /// values set in OnDisable or OnDestroy while quitting are not, so call SaveStore.Flush there.
    /// </summary>
    [AddComponentMenu("")]
    [DefaultExecutionOrder(32000)]
    public sealed class SaveStoreFlusher : MonoBehaviour
    {
        private static SaveStoreFlusher _instance;

        private float _elapsed;
        private bool  _quitting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;

        /// <summary>Before any pause: a component created inside a pause or quit message might not receive that message.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreateAtStartup() => Ensure();

        /// <summary>False outside Play Mode, where nothing would tell it to flush.</summary>
        internal static bool Ensure()
        {
            if (_instance) return true;
            if (!Application.isPlaying) return false;

            var go = new GameObject(nameof(SaveStoreFlusher)) { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<SaveStoreFlusher>();
            return true;
        }

        private void Update()
        {
            SaveWriteQueue.RaiseFailures();
            SaveSlots.Tick(Time.unscaledDeltaTime);
            AutoFlush();
        }

        private void AutoFlush()
        {
            float interval = SaveStore.AutoFlushInterval;
            _elapsed = interval > 0f ? _elapsed + Time.unscaledDeltaTime : 0f;
            if (interval <= 0f || _elapsed < interval) return;

            _elapsed = 0f;
            SaveStore.AutoFlush();
        }

        // The system may kill the app after either message: when they return, everything is on disk.
        private void OnApplicationPause(bool pause)
        {
            if (_quitting) return;
            SaveWriteQueue.Inline = pause;
            if (pause) WriteEverything();
        }

        private void OnApplicationQuit()
        {
            _quitting             = true;
            SaveWriteQueue.Inline = true;
            WriteEverything();
        }

        private static void WriteEverything()
        {
            SaveStore.FlushAll();
            SaveWriteQueue.SettleAll();
            SaveSlots.WriteMeta();
            SaveWriteQueue.RaiseFailures();
        }
    }
}
