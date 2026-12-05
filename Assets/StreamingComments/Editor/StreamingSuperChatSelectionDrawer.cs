using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(StreamingSuperChatSelection))]
public class StreamingSuperChatSelectionDrawer : PropertyDrawer
{
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        return EditorGUIUtility.singleLineHeight * 2 + EditorGUIUtility.standardVerticalSpacing;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);
        var data = property.FindPropertyRelative("data");
        var id = property.FindPropertyRelative("cardId");
        position.height = EditorGUIUtility.singleLineHeight;
        EditorGUI.BeginChangeCheck();
        EditorGUI.PropertyField(position, data, label);
        if (EditorGUI.EndChangeCheck()) id.stringValue = "";

        position.y += position.height + EditorGUIUtility.standardVerticalSpacing;
        var catalog = data.objectReferenceValue as StreamingSuperChatData;
        var names = new List<string> { string.IsNullOrEmpty(id.stringValue) ? "選んでください" : "選択したカードがありません" };
        var ids = new List<string> { "" };
        int selected = 0;
        if (catalog != null)
        {
            foreach (var card in catalog.Cards)
            {
                if (card == null) continue;
                names.Add($"Element {ids.Count - 1}  {card.DisplayName}");
                ids.Add(card.Id);
                if (card.Id == id.stringValue) selected = ids.Count - 1;
            }
        }

        using (new EditorGUI.DisabledScope(catalog == null || data.hasMultipleDifferentValues))
        {
            EditorGUI.BeginChangeCheck();
            int next = EditorGUI.Popup(position, "出すスパチャ", selected, names.ToArray());
            if (EditorGUI.EndChangeCheck()) id.stringValue = ids[next];
        }
        EditorGUI.EndProperty();
    }
}
