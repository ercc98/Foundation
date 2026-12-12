using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using ErccDev.Foundation.Core.Achievements;
using ErccDev.Foundation.Core.Bootstrap;
using ErccDev.Foundation.Core.Collection;

namespace ErccDev.Foundation.Editor
{
    /// <summary>Editor menu items: create the bootstrap root, validate authored ids.</summary>
    public static class FoundationMenu
    {
        private const string LoaderType = "ErccDev.Foundation.Loader.SceneLoader, ErccDev.Foundation.Loader";

        // ---------- Create Foundation Root ----------
        [MenuItem("ErccDev/Foundation/Create Foundation Root")]
        public static FoundationRoot CreateFoundationRoot()
        {
            var existing = UnityEngine.Object.FindAnyObjectByType<FoundationRoot>();
            if (existing != null) { Selection.activeObject = existing; return existing; }

            var go = new GameObject("FoundationRoot");
            Undo.RegisterCreatedObjectUndo(go, "Create Foundation Root");
            var root = go.AddComponent<FoundationRoot>();

            // The loader lives in an optional assembly: reach it by name, as its own root object (it persists itself).
            var loaderType = Type.GetType(LoaderType);
            if (loaderType != null)
            {
                // Reuse a loader already in the scene: a second one would just destroy itself at runtime.
                var existingLoader = UnityEngine.Object.FindAnyObjectByType(loaderType) as Component;
                var loader = existingLoader != null ? existingLoader.gameObject : new GameObject("SceneLoader");
                if (existingLoader == null)
                {
                    loader.AddComponent(loaderType);
                    Undo.RegisterCreatedObjectUndo(loader, "Create Foundation Root");
                }

                var so = new SerializedObject(root);
                so.FindProperty("loader").objectReferenceValue = loader;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            Selection.activeObject = go;
            return root;
        }

        // ---------- Validate ids ----------
        [MenuItem("ErccDev/Foundation/Validate Catalogs and Achievements")]
        public static int ValidateIds()
        {
            int problems = 0;

            foreach (var catalog in LoadAll<CollectionCatalog>())
                foreach (var id in catalog.FindDuplicateIds())
                { problems++; Debug.LogWarning($"[Foundation] Duplicate collection entry id '{id}' in catalog '{catalog.name}'.", catalog); }

            var all = LoadAll<AchievementDefinition>();
            foreach (var id in AchievementDefinition.FindDuplicateIds(all))
            { problems++; Debug.LogWarning($"[Foundation] Duplicate achievement id '{id}' across achievement definitions."); }

            Debug.Log(problems == 0 ? "[Foundation] Validation passed: no duplicate ids." : $"[Foundation] Validation found {problems} duplicate id(s).");
            return problems;
        }

        // ---------- Helpers ----------
        private static List<T> LoadAll<T>() where T : UnityEngine.Object
        {
            var list = new List<T>();
            foreach (var guid in AssetDatabase.FindAssets($"t:{typeof(T).Name}"))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) list.Add(asset);
            }
            return list;
        }
    }
}
