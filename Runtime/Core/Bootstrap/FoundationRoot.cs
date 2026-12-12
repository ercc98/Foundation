using UnityEngine;
using ErccDev.Foundation.Audio;
using ErccDev.Foundation.Core.Events;
using ErccDev.Foundation.Core.Notifications;
using ErccDev.Foundation.Core.Save;

namespace ErccDev.Foundation.Core.Bootstrap
{
    /// <summary>
    /// Drop-in bootstrap: wires EventBus, Save, Notifications, Audio and Loader in that order, only what is assigned,
    /// reusing any service that already exists. Slots take a scene instance or a prefab asset.
    /// Keep it on its own top-level GameObject. Auto-create from <c>Resources/FoundationRoot</c> is off by default (<see cref="AutoCreate"/>).
    /// </summary>
    // Concrete by design (fixed step order): games extend it by overriding the protected Boot* steps, so no interface/base pair.
    // The loader slot is a plain GameObject so core needs no Loader reference; a second loader destroys itself (SceneLoader.Awake).
    [DefaultExecutionOrder(-1000)]
    public class FoundationRoot : MonoBehaviour
    {
        public const string ResourceName = "FoundationRoot";

        public static FoundationRoot Instance { get; private set; }

        /// <summary>Set before the first scene loads (from a [RuntimeInitializeOnLoadMethod(AfterAssembliesLoaded)] method: SubsystemRegistration resets it) to spawn <c>Resources/FoundationRoot</c> automatically.</summary>
        public static bool AutoCreate { get; set; }

        [Header("Services (all optional; only what is assigned is wired)")]
        [SerializeField] private bool createEventBus = true;
        [Tooltip("MonoBehaviour implementing ISaveService; installed through SaveService.SetDefault.")]
        [SerializeField] private MonoBehaviour saveService;
        [SerializeField] private NotificationManagerBase notifications;
        [SerializeField] private AudioManagerBase audioManager;
        [Tooltip("Any object that holds the scene loader (e.g. a prefab with SceneLoader). Kept as a GameObject: core does not reference the Loader module.")]
        [SerializeField] private GameObject loader;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Instance = null; AutoCreate = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoCreateRoot() { if (AutoCreate) TryAutoCreate(); }

        /// <summary>Spawns the root from a Resources prefab unless one exists. Returns true when it created one.</summary>
        public static bool TryAutoCreate(string resourceName = ResourceName)
        {
            if (Instance != null) return false;
            var prefab = Resources.Load<FoundationRoot>(resourceName);
            if (prefab == null) return false;
            Instantiate(prefab);
            return true;
        }

        protected virtual void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(transform.root.gameObject);   // a child root still persists (with its parents)

            BootEventBus();
            BootSave();
            BootNotifications();
            BootAudio();
            BootLoader();
        }

        protected virtual void OnDestroy() { if (Instance == this) Instance = null; }

        // ---------- Steps ----------
        protected virtual void BootEventBus()
        {
            if (!createEventBus || EventBus.Instance != null) return;
            new GameObject("EventBus").AddComponent<EventBus>();   // Awake registers it and keeps it alive
        }

        protected virtual void BootSave()
        {
            if (saveService is not ISaveService svc) return;

            // The facade outlives scenes: keep the service's object alive (a prefab asset is instantiated first).
            var go = saveService.gameObject;
            if (!go.scene.IsValid())
            {
                var clone = Instantiate(saveService);
                svc = (ISaveService)clone;
                go  = clone.gameObject;
            }
            DontDestroyOnLoad(go.transform.root.gameObject);
            SaveService.SetDefault(svc);
        }

        protected virtual void BootNotifications()
        {
            if (notifications == null || FindAnyObjectByType<NotificationManagerBase>() != null) return;
            Adopt(notifications);
        }

        protected virtual void BootAudio()
        {
            if (audioManager == null || FindAnyObjectByType<AudioManagerBase>() != null) return;
            Adopt(audioManager);
        }

        protected virtual void BootLoader()
        {
            if (loader == null) return;
            Adopt(loader);
        }

        // ---------- Helpers ----------
        // A scene instance is used in place; a prefab asset is instantiated as its own root (managers call
        // DontDestroyOnLoad themselves, which only works on root objects) and kept alive.
        private static void Adopt(Component target) => Adopt(target.gameObject);

        private static void Adopt(GameObject target)
        {
            if (target.scene.IsValid()) return;
            DontDestroyOnLoad(Instantiate(target));
        }

#if UNITY_EDITOR
        private void OnValidate() => WiringCheck.Implements<ISaveService>(this, saveService, nameof(saveService));
#endif
    }
}
