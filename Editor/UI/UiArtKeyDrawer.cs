using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using ErccDev.Foundation.UI.UGUI;

namespace ErccDev.Foundation.UI.Editor
{
    /// <summary>The keys an inspector offers.</summary>
    internal static class UiArtKeyList
    {
        private static IEnumerable<string> BuiltIn
            => typeof(UiArtKeys).GetFields(BindingFlags.Public | BindingFlags.Static)
                                .Where(f => f.IsLiteral)
                                .Select(f => (string)f.GetRawConstantValue());

        /// <summary>The built-in keys and those of the set and its fallbacks.</summary>
        public static IEnumerable<string> For(params UiArtSet[] sets)
        {
            var keys = new List<string>(BuiltIn);
            foreach (var first in sets)
            {
                int depth = 0;
                for (var set = first; set && depth < 8; set = set.fallback, depth++)
                    keys.AddRange(set.entries.Select(e => e.key));
            }
            return keys.Where(k => !string.IsNullOrEmpty(k)).Distinct();
        }

        public static UiArtSet[] InProject()
            => AssetDatabase.FindAssets("t:UiArtSet")
                            .Select(g => AssetDatabase.LoadAssetAtPath<UiArtSet>(AssetDatabase.GUIDToAssetPath(g)))
                            .ToArray();
    }

    [CustomPropertyDrawer(typeof(UiArtKeyAttribute))]
    internal sealed class UiArtKeyDrawer : PropertyDrawer
    {
        private const float ButtonWidth = 20f;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.String)
            {
                EditorGUI.PropertyField(position, property, label);
                return;
            }

            var field = new Rect(position.x, position.y, position.width - ButtonWidth, position.height);
            EditorGUI.PropertyField(field, property, label);

            var button = new Rect(field.xMax, position.y, ButtonWidth, position.height);
            if (EditorGUI.DropdownButton(button, GUIContent.none, FocusType.Keyboard)) Show(button, property.Copy());
        }

        private static void Show(Rect at, SerializedProperty property)
        {
            var menu = new GenericMenu();
            foreach (var key in UiArtKeyList.For(UiArtKeyList.InProject()))
            {
                menu.AddItem(new GUIContent(key), property.stringValue == key, () =>
                {
                    property.stringValue = key;
                    property.serializedObject.ApplyModifiedProperties();
                });
            }
            menu.DropDown(at);
        }
    }
}
