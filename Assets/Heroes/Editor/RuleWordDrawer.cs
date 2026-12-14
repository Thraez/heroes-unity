using System.Collections.Generic;
using Heroes.Presentation;
using UnityEditor;
using UnityEngine;

namespace Heroes.Editor
{
    /// <summary>
    /// Dropdown for [RuleWord] string fields: offers the words the rules know (RuleWords.Valid, read from Logic/Data.cs).
    /// The value stays a plain string. A word the rules do not know is shown in red as "(unknown)" and kept until you pick
    /// another, so opening the Inspector never rewrites anything.
    /// </summary>
    [CustomPropertyDrawer(typeof(RuleWordAttribute))]
    public sealed class RuleWordDrawer : PropertyDrawer
    {
        const string None = "(none)";

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.String) { EditorGUI.PropertyField(position, property, label); return; }
            var kind = ((RuleWordAttribute)attribute).Kind;
            var words = RuleWords.Valid(kind);
            bool allowEmpty = RuleWords.AllowsEmpty(kind);
            string cur = property.stringValue ?? "";

            var values = new List<string>(); var shown = new List<GUIContent>();
            if (allowEmpty) { values.Add(""); shown.Add(new GUIContent(None)); }
            foreach (var w in words) { values.Add(w); shown.Add(new GUIContent(w)); }
            int idx = values.IndexOf(cur);
            bool unknown = idx < 0;
            if (unknown)
            {
                values.Add(cur);
                shown.Add(new GUIContent(cur.Length == 0 ? "(empty, not allowed)" : cur + " (unknown)"));
                idx = values.Count - 1;
            }

            EditorGUI.BeginProperty(position, label, property);
            var old = GUI.color;
            if (unknown) GUI.color = new Color(1f, 0.55f, 0.5f);
            EditorGUI.BeginChangeCheck();
            int pick = EditorGUI.Popup(position, label, idx, shown.ToArray());
            if (EditorGUI.EndChangeCheck() && pick != idx) property.stringValue = values[pick];
            GUI.color = old;
            EditorGUI.EndProperty();
        }
    }
}
