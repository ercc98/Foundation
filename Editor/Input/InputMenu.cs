using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ErccDev.Foundation.Input.Editor
{
    /// <summary>GameObject menu entries for the touch control prefabs.</summary>
    public static class InputMenu
    {
        const string Folder   = "/Input/UGUI/Prefabs/";
        const string UndoName = "Create Touch Control";

        [MenuItem("GameObject/ErccDev/Input/Touch Controls", false, 10)]
        static void MenuTouchControls(MenuCommand command) { if (RunsOnce(command)) CreateTouchControls(); }

        [MenuItem("GameObject/ErccDev/Input/Virtual Joystick", false, 10)]
        static void MenuJoystick(MenuCommand command) { if (RunsOnce(command)) CreateVirtualJoystick(command.context as GameObject); }

        [MenuItem("GameObject/ErccDev/Input/Touch Button", false, 10)]
        static void MenuButton(MenuCommand command) { if (RunsOnce(command)) CreateTouchButton(command.context as GameObject); }

        // A GameObject menu item runs once per selected object.
        static bool RunsOnce(MenuCommand command) => command.context == null || command.context == Selection.activeObject;

        // ---------- Create ----------

        /// <summary>The whole control set; it brings its own Canvas, so it goes at the scene root.</summary>
        public static GameObject CreateTouchControls() => Create("TouchControls", null);

        public static GameObject CreateVirtualJoystick(GameObject context = null) => Create("VirtualJoystick", CanvasParent(context));

        public static GameObject CreateTouchButton(GameObject context = null) => Create("TouchButton", CanvasParent(context));

        /// <summary>The prefab shipped with the package, wherever the package is installed.</summary>
        public static GameObject LoadPrefab(string name)
        {
            var path = AssetDatabase.FindAssets(name + " t:Prefab")
                                    .Select(AssetDatabase.GUIDToAssetPath)
                                    .FirstOrDefault(p => p.EndsWith(Folder + name + ".prefab"));

            return path != null ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : null;
        }

        static GameObject Create(string name, Transform parent)
        {
            var prefab = LoadPrefab(name);
            if (prefab == null)
            {
                Debug.LogError($"[InputMenu] Prefab '{name}' not found.");
                return null;
            }

            EnsureEventSystem();

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Undo.RegisterCreatedObjectUndo(instance, UndoName);
            Selection.activeGameObject = instance;
            return instance;
        }

        // ---------- Scene needs ----------

        static Transform CanvasParent(GameObject context)
        {
            if (context != null && context.GetComponentInParent<Canvas>() != null)
                return context.transform;

            var canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas != null) return canvas.transform;

            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight  = 0.5f;

            Undo.RegisterCreatedObjectUndo(go, UndoName);
            return go.transform;
        }

        // Only creates one when there is none: an existing EventSystem is never touched.
        static void EnsureEventSystem()
        {
            var existing = Object.FindAnyObjectByType<EventSystem>();
            if (existing != null)
            {
#if !ENABLE_LEGACY_INPUT_MANAGER
                if (existing.GetComponent<StandaloneInputModule>() != null)
                    Debug.LogWarning("[InputMenu] The EventSystem uses StandaloneInputModule, which cannot work with the Input System only. " +
                                     "Replace it with InputSystemUIInputModule.", existing);
#endif
                return;
            }

            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(go, UndoName);
        }
    }
}
