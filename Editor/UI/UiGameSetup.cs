using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ErccDev.Foundation.UI.UGUI;

namespace ErccDev.Foundation.UI.Editor
{
    /// <summary>
    /// Gives a game its own theme: a copy of a shipped look in <c>Resources/UiTheme</c>, with its own palette, style and
    /// art set. Package assets are read only in a game, so they are copied.
    /// </summary>
    internal sealed class UiGameSetup : EditorWindow
    {
        private const string Themes = "/Runtime/UI/UGUI/Themes/", ProjectTheme = "UiTheme";

        private string _folder = "Assets/UI";
        private int _look;

        [MenuItem("ErccDev/UI/Set Up Game Theme")]
        private static void Open() => GetWindow<UiGameSetup>(true, "Set Up Game Theme");

        private void OnGUI()
        {
            _folder = EditorGUILayout.TextField("Folder", _folder);

            var looks = Looks().ToArray();
            _look = EditorGUILayout.Popup("Starting look", _look, looks.Select(t => t.name).ToArray());

            using var scope = new EditorGUI.DisabledScope(looks.Length == 0 || _folder != "Assets" && !_folder.StartsWith("Assets/"));
            if (!GUILayout.Button("Set up")) return;

            Run(_folder, looks[Mathf.Clamp(_look, 0, looks.Length - 1)]);
            Close();
        }

        /// <summary>The themes shipped in the package: a new one needs no code.</summary>
        internal static IEnumerable<UiTheme> Looks()
            => AssetDatabase.FindAssets("t:UiTheme")
                            .Select(AssetDatabase.GUIDToAssetPath)
                            .Where(p => p.Contains(Themes))
                            .OrderByDescending(p => p)   // Toy first
                            .Select(AssetDatabase.LoadAssetAtPath<UiTheme>);

        /// <summary>The project theme: the existing one, selected and untouched, or a new one copied from the look.</summary>
        internal static UiTheme Run(string folder, UiTheme look)
        {
            var existing = Resources.Load<UiTheme>(ProjectTheme);
            if (existing) return Select(existing);

            folder = folder.TrimEnd('/');
            var theme = Instantiate(look);
            theme.palette = Copy(look.palette, folder + "/UiPalette.asset");
            theme.style   = Copy(look.style, folder + "/UiStyle.asset");

            // Filled before it is written: a later import may reload it from disk.
            var art = CreateInstance<UiArtSet>();
            art.fallback = look.art;
            theme.art = Create(art, folder + "/UiArt.asset");

            Create(theme, folder + "/Resources/" + ProjectTheme + ".asset");
            AssetDatabase.SaveAssets();
            return Select(theme);
        }

        private static UiTheme Select(UiTheme theme)
        {
            Selection.activeObject = theme;
            EditorGUIUtility.PingObject(theme);
            return theme;
        }

        private static T Copy<T>(T source, string path) where T : ScriptableObject
            => source ? Create(Instantiate(source), path) : null;

        // Never over a file: what a game has is its own.
        private static T Create<T>(T asset, string path) where T : ScriptableObject
        {
            Folders(Path.GetDirectoryName(path).Replace('\\', '/'));
            AssetDatabase.CreateAsset(asset, AssetDatabase.GenerateUniqueAssetPath(path));
            return asset;
        }

        private static void Folders(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            Folders(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
