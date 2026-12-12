using UnityEngine;
using UnityEngine.InputSystem;
using ErccDev.Foundation.Core.Collection;
using ErccDev.Foundation.Core.Notifications;
using ErccDev.Foundation.Input.Touch;

namespace ErccDev.Foundation.Samples.QuickStart
{
    /// <summary>Quick Start: FoundationRoot wires the services; this script only uses them. Press the on-screen buttons, or touch/click to see the input.</summary>
    public class QuickStartDemo : MonoBehaviour
    {
        [SerializeField] private CollectionManagerBase collection;
        [SerializeField] private CollectionCatalog     catalog;

        private SteeringTouchInputSystem _input;
        private InputActionAsset _asset;
        private SteeringTouchInputConfig _config;
        private int _next;

        private void Start()
        {
            // Pointer actions built in code so the sample needs no input-action asset file; a real game assigns its own config.
            _asset = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = _asset.AddActionMap("Pointer");
            var position = map.AddAction("position", InputActionType.Value,  "<Pointer>/position");
            var press    = map.AddAction("press",    InputActionType.Button, "<Pointer>/press");

            var config = _config = ScriptableObject.CreateInstance<SteeringTouchInputConfig>();
            config.pointerPosition = InputActionReference.Create(position);
            config.pointerPress    = InputActionReference.Create(press);

            var go = new GameObject("SteeringInput");
            go.SetActive(false);                       // set the config before Awake/OnEnable run
            _input = go.AddComponent<SteeringTouchInputSystem>();
            _input.Config = config;
            go.SetActive(true);
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(20, 20, 420, 320), GUI.skin.box);
            GUILayout.Label("ErccDev Foundation - Quick Start");

            if (GUILayout.Button("Push a notification"))
                NotificationService.Notify("Hello", "Pushed through the NotificationService facade.");

            if (catalog != null && collection != null && GUILayout.Button("Discover next entry"))
            {
                var entry = catalog.Entries[_next++ % catalog.Count];
                if (!collection.Discover(entry.entryId)) NotificationService.Notify("Already discovered", entry.title);
            }

            if (collection != null) GUILayout.Label($"Collection: {collection.DiscoveredCount}/{collection.TotalCount}");
            if (_input != null)     GUILayout.Label($"Touching: {_input.IsTouching}   SteeringX: {_input.SteeringX:0.00}");
            GUILayout.EndArea();
        }

        private void OnDestroy() { if (_asset != null) Destroy(_asset); if (_config != null) Destroy(_config); }
    }
}
