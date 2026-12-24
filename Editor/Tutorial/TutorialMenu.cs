using System.Linq;
using ErccDev.Foundation.Core.Tutorial.UGUI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace ErccDev.Foundation.Tutorial.Editor
{
    /// <summary>GameObject menu entries of the tutorial: the ready prefab, and marking a selection as a target.</summary>
    public static class TutorialMenu
    {
        const string PrefabPath = "/Tutorial/UGUI/Prefabs/Tutorial.prefab";
        const string UndoName   = "Create Tutorial";

        [MenuItem("GameObject/ErccDev/Tutorial/Tutorial", false, 10)]
        static void MenuTutorial(MenuCommand command) { if (RunsOnce(command)) CreateTutorial(); }

        [MenuItem("GameObject/ErccDev/Tutorial/Mark as Target", false, 11)]
        static void MenuTarget(MenuCommand command)
        {
            if (!RunsOnce(command)) return;
            foreach (var go in Selection.gameObjects) MarkAsTarget(go);
        }

        // A GameObject menu item runs once per selected object.
        static bool RunsOnce(MenuCommand command) => command.context == null || command.context == Selection.activeObject;

        // ---------- Create ----------

        public static GameObject CreateTutorial()
        {
            var prefab = LoadPrefab();
            if (prefab == null)
            {
                Debug.LogError("[TutorialMenu] Tutorial.prefab not found.");
                return null;
            }

            EnsureEventSystem();
            if (!Resources.Load<TMP_Settings>("TMP Settings"))
                Debug.LogWarning("[TutorialMenu] The tutorial text needs TextMeshPro's resources: " +
                                 "Window > TextMeshPro > Import TMP Essential Resources.");

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, UndoName);
            Selection.activeGameObject = instance;
            return instance;
        }

        /// <summary>The prefab shipped with the package, wherever the package is installed.</summary>
        public static GameObject LoadPrefab()
        {
            var path = AssetDatabase.FindAssets("Tutorial t:Prefab")
                                    .Select(AssetDatabase.GUIDToAssetPath)
                                    .FirstOrDefault(p => p.EndsWith(PrefabPath));

            return path != null ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : null;
        }

        /// <summary>Adds a TutorialTarget with the object's name as id. One that has an id keeps it.</summary>
        public static TutorialTarget MarkAsTarget(GameObject go)
        {
            var target = go.GetComponent<TutorialTarget>();
            if (!target) target = Undo.AddComponent<TutorialTarget>(go);

            var so = new SerializedObject(target);
            var id = so.FindProperty("targetId");
            if (string.IsNullOrEmpty(id.stringValue))
            {
                id.stringValue = go.name;
                so.ApplyModifiedProperties();
            }
            return target;
        }

        // ---------- Scene needs ----------

        // Only creates one when there is none: an existing EventSystem is never touched.
        static void EnsureEventSystem()
        {
            var existing = Object.FindAnyObjectByType<EventSystem>();
            if (existing != null)
            {
                if (existing.GetComponent<InputSystemUIInputModule>() == null)
                    Debug.LogWarning("[TutorialMenu] The EventSystem has no InputSystemUIInputModule. If the tutorial buttons do not " +
                                     "respond, replace its input module with that one.", existing);
                return;
            }

            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(go, UndoName);
        }
    }
}
