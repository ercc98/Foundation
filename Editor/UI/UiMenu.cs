using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using ErccDev.Foundation.UI.UGUI;

namespace ErccDev.Foundation.UI.Editor
{
    /// <summary>GameObject menu entries for the UI prefabs, taken from the family of the theme in use.</summary>
    internal static class UiMenu
    {
        private const string Menu = "GameObject/ErccDev/UI/", Folder = "/Runtime/UI/UGUI/Prefabs/", UndoName = "Create UI", CanvasName = "UiCanvas";

        [MenuItem(Menu + "UiCanvas", false, 10)]      private static void Canvas(MenuCommand c)      => Run(CanvasName, c);
        [MenuItem(Menu + "Screen", false, 10)]        private static void Screen(MenuCommand c)      => Run("Screen", c);
        [MenuItem(Menu + "ButtonLarge", false, 10)]   private static void ButtonLarge(MenuCommand c) => Run("ButtonLarge", c);
        [MenuItem(Menu + "Button", false, 10)]        private static void Button(MenuCommand c)      => Run("Button", c);
        [MenuItem(Menu + "ButtonStack", false, 10)]   private static void ButtonStack(MenuCommand c) => Run("ButtonStack", c);
        [MenuItem(Menu + "ButtonIcon", false, 10)]    private static void ButtonIcon(MenuCommand c)  => Run("ButtonIcon", c);
        [MenuItem(Menu + "Panel", false, 10)]         private static void Panel(MenuCommand c)       => Run("Panel", c);
        [MenuItem(Menu + "Chip", false, 10)]          private static void Chip(MenuCommand c)        => Run("Chip", c);
        [MenuItem(Menu + "Stat", false, 10)]          private static void Stat(MenuCommand c)        => Run("Stat", c);
        [MenuItem(Menu + "Stars", false, 10)]         private static void Stars(MenuCommand c)       => Run("Stars", c);
        [MenuItem(Menu + "Reward", false, 10)]        private static void Reward(MenuCommand c)      => Run("Reward", c);
        [MenuItem(Menu + "SettingRow", false, 10)]    private static void SettingRow(MenuCommand c)  => Run("SettingRow", c);
        [MenuItem(Menu + "ProgressBar", false, 10)]   private static void ProgressBar(MenuCommand c) => Run("ProgressBar", c);
        [MenuItem(Menu + "Popup", false, 10)]         private static void Popup(MenuCommand c)       => Run("Popup", c);

        // Only in the cut families.
        [MenuItem(Menu + "Page", false, 30)]          private static void Page(MenuCommand c)        => Run("Page", c);
        [MenuItem(Menu + "Score", false, 30)]         private static void Score(MenuCommand c)       => Run("Score", c);
        [MenuItem(Menu + "StatColumn", false, 30)]    private static void StatColumn(MenuCommand c)  => Run("StatColumn", c);

        // Ready screens.
        [MenuItem(Menu + "Home", false, 20)]             private static void Home(MenuCommand c)           => Run("Home", c);
        [MenuItem(Menu + "Settings", false, 20)]         private static void Settings(MenuCommand c)       => Run("Settings", c);
        [MenuItem(Menu + "Pause", false, 20)]            private static void Pause(MenuCommand c)          => Run("Pause", c);
        [MenuItem(Menu + "Results", false, 20)]          private static void Results(MenuCommand c)        => Run("Results", c);
        [MenuItem(Menu + "Collection", false, 20)]       private static void Collection(MenuCommand c)     => Run("Collection", c);
        [MenuItem(Menu + "CollectionCard", false, 20)]   private static void CollectionCard(MenuCommand c) => Run("CollectionCard", c);
        [MenuItem(Menu + "Toast", false, 20)]            private static void Toast(MenuCommand c)          => Run("Toast", c);
        [MenuItem(Menu + "Carousel", false, 20)]         private static void Carousel(MenuCommand c)       => Run("Carousel", c);
        [MenuItem(Menu + "Modes", false, 20)]            private static void Modes(MenuCommand c)          => Run("Modes", c);
        [MenuItem(Menu + "ModeCard", false, 20)]         private static void ModeCard(MenuCommand c)       => Run("ModeCard", c);

        // The same in every family, each with its own canvas or none.
        [MenuItem(Menu + "GrowCurtain", false, 40)]        private static void Grow(MenuCommand c)     => Run("GrowCurtain", c);
        [MenuItem(Menu + "RollAwayCurtain", false, 40)]    private static void Roll(MenuCommand c)     => Run("RollAwayCurtain", c);
        [MenuItem(Menu + "SweepCurtain", false, 40)]       private static void Sweep(MenuCommand c)    => Run("SweepCurtain", c);
        [MenuItem(Menu + "BandsCurtain", false, 40)]       private static void Bands(MenuCommand c)    => Run("BandsCurtain", c);
#if FOUNDATION_ADDRESSABLES
        // Without Addressables its script does not compile.
        [MenuItem(Menu + "CurtainSceneLoader", false, 40)] private static void Loader(MenuCommand c)   => Run("CurtainSceneLoader", c);
#endif

        private const string SharedFolder = "Shared";
        private const string LoaderName = "CurtainSceneLoader", LoaderFolder = "Runtime/Loader/UGUI/Prefabs/";
        private static readonly string[] SharedNames = { "GrowCurtain", "RollAwayCurtain", "SweepCurtain", "BandsCurtain", "CurtainSceneLoader" };

        // A GameObject menu item runs once per selected object.
        private static void Run(string name, MenuCommand command)
        {
            if (command.context == null || command.context == Selection.activeObject) Create(name, command.context as GameObject);
        }

        // ---------- Create ----------

        /// <summary>The prefab under the canvas of <paramref name="context"/>, or a new one; null when the family has none.</summary>
        internal static GameObject Create(string name, GameObject context)
        {
            bool isCanvas = name == CanvasName || SharedNames.Contains(name);   // these go to the root
            var parent = isCanvas ? null : CanvasOf(context);
            var family = FamilyFor(parent ? parent.gameObject : null);

            var prefab = Load(family, name);
            var canvas = isCanvas || parent ? null : Load(family, CanvasName);
            if (!prefab || !isCanvas && !parent && !canvas)
            {
                Debug.LogWarning($"[UI] The {family} family has no {name} prefab.");
                return null;
            }

            if (!PrefabStageUtility.GetCurrentPrefabStage()) EnsureEventSystem();   // never into a prefab
            if (canvas) parent = Spawn(canvas, null).transform;

            var instance = Spawn(prefab, parent);
            Selection.activeGameObject = instance;
            return instance;
        }

        internal static UiFamily FamilyFor(GameObject context)
        {
            var provider = context ? context.GetComponentInParent<UiThemeProvider>(true) : null;
            var theme = provider ? provider.Theme : Resources.Load<UiTheme>("UiTheme");
            return theme && theme.style ? theme.style.family : UiFamily.Raised;
        }

        internal static GameObject Load(UiFamily family, string name)
        {
            var end = Folder + (SharedNames.Contains(name) ? SharedFolder : family.ToString()) + "/" + name + ".prefab";
            if (name == LoaderName)
#if FOUNDATION_ADDRESSABLES
                end = LoaderFolder + name + ".prefab";   // next to its script
#else
                return null;
#endif
            var path = AssetDatabase.FindAssets(name + " t:Prefab")
                                    .Select(AssetDatabase.GUIDToAssetPath)
                                    .FirstOrDefault(p => p.EndsWith(end));
            return path != null ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : null;
        }

        private static GameObject Spawn(GameObject prefab, Transform parent)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (!parent) StageUtility.PlaceGameObjectInCurrentStage(instance);   // Prefab Mode has its own scene
            Undo.RegisterCreatedObjectUndo(instance, UndoName);
            return instance;
        }

        // ---------- Scene needs ----------

        private static Transform CanvasOf(GameObject context)
        {
            if (context && context.GetComponentInParent<UnityEngine.Canvas>()) return context.transform;

            // In Prefab Mode only the open prefab is on screen.
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            var canvas = stage ? stage.prefabContentsRoot.GetComponentInChildren<UnityEngine.Canvas>()
                               : Object.FindAnyObjectByType<UnityEngine.Canvas>();
            return canvas ? canvas.transform : null;
        }

        // Only creates one when there is none: an existing EventSystem is never touched.
        private static void EnsureEventSystem()
        {
            var existing = Object.FindAnyObjectByType<EventSystem>();
            if (existing)
            {
                if (!existing.GetComponent<InputSystemUIInputModule>())
                    Debug.LogWarning("[UI] The EventSystem has no InputSystemUIInputModule. If the UI does not respond, " +
                                     "replace its input module with that one.", existing);
                return;
            }

            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(go, UndoName);
        }
    }
}
