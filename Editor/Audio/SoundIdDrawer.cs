using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace ErccDev.Foundation.Audio.Editor
{
    /// <summary>Draws a [SoundId] string as a searchable list of ids. It never changes the value by itself, not even one that no group has.</summary>
    [CustomPropertyDrawer(typeof(SoundIdAttribute))]
    internal class SoundIdDrawer : PropertyDrawer
    {
        private const float ToggleWidth = 24f;

        private static readonly GUIContent AsText = new("T", "Type the id");
        private static readonly GUIContent AsList = new("≡", "Pick the id from the list");

        private readonly HashSet<string> _typed = new();   // property paths drawn as text; one drawer serves a whole array

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.String)
            {
                EditorGUI.LabelField(position, label.text, "Use [SoundId] with a string.");
                return;
            }

            label = EditorGUI.BeginProperty(position, label, property);
            var  field  = new Rect(position) { width = position.width - ToggleWidth - 2f };
            var  toggle = new Rect(position) { xMin  = position.xMax  - ToggleWidth };
            bool typed  = _typed.Contains(property.propertyPath);

            if (typed) DrawText(field, property, label);
            else       DrawList(field, property, label);

            if (GUI.Button(toggle, typed ? AsList : AsText, EditorStyles.miniButton) && !_typed.Remove(property.propertyPath))
                _typed.Add(property.propertyPath);
            EditorGUI.EndProperty();
        }

        private static void DrawText(Rect rect, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginChangeCheck();
            EditorGUI.showMixedValue = property.hasMultipleDifferentValues;
            string value = EditorGUI.TextField(rect, label, property.stringValue);
            EditorGUI.showMixedValue = false;
            if (EditorGUI.EndChangeCheck()) property.stringValue = value;
        }

        private static void DrawList(Rect rect, SerializedProperty property, GUIContent label)
        {
            rect = EditorGUI.PrefixLabel(rect, label);
            string text = property.hasMultipleDifferentValues ? "—" : SoundIdIndex.Describe(property.stringValue);
            if (!EditorGUI.DropdownButton(rect, new GUIContent(text, text), FocusType.Keyboard)) return;

            var target = property.Copy();   // the choice comes in a later event
            new Dropdown(id =>
            {
                target.serializedObject.Update();
                target.stringValue = id;
                target.serializedObject.ApplyModifiedProperties();
            }).Show(rect);
        }

        // ---------- List ----------
        private sealed class Dropdown : AdvancedDropdown
        {
            private readonly Action<string> _picked;

            public Dropdown(Action<string> picked) : base(new AdvancedDropdownState())
            {
                _picked     = picked;
                minimumSize = new Vector2(220f, 260f);
            }

            protected override AdvancedDropdownItem BuildRoot()
            {
                var root = new AdvancedDropdownItem("Sound ids");
                root.AddChild(new Choice("(none)", ""));
                foreach (var item in SoundIdIndex.Items) root.AddChild(new Choice(item.Path, item.Id));
                return root;
            }

            protected override void ItemSelected(AdvancedDropdownItem item)
            {
                if (item is Choice choice) _picked(choice.SoundId);
            }

            private sealed class Choice : AdvancedDropdownItem
            {
                public readonly string SoundId;
                public Choice(string text, string soundId) : base(text) => SoundId = soundId;
            }
        }
    }
}
