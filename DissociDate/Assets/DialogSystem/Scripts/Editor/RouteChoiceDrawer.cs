using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(RouteChoice))]
public class RouteChoiceDrawer : PropertyDrawer
{
    private const float Gap = 4f;
    private const float Pad = 4f;

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float headerH = EditorGUIUtility.singleLineHeight;
        if (!property.isExpanded) return headerH;

        var choiceText = property.FindPropertyRelative("choiceText");
        var responseSeq = property.FindPropertyRelative("responseSequence");
        var modifiers = property.FindPropertyRelative("modifiers");

        float h = headerH + Gap + Pad;
        h += EditorGUI.GetPropertyHeight(choiceText, true) + Gap;
        h += EditorGUI.GetPropertyHeight(responseSeq, true) + Gap;
        h += VariableModifierListDrawer.GetHeight(modifiers);
        h += Pad;
        return h;
    }

    public override void OnGUI(Rect pos, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(pos, label, property);

        var choiceText = property.FindPropertyRelative("choiceText");
        var responseSeq = property.FindPropertyRelative("responseSequence");
        var modifiers = property.FindPropertyRelative("modifiers");

        // ---- Foldout header (muestra el choiceText en vez de "Element N") ----
        Rect foldRect = new(pos.x, pos.y, pos.width, EditorGUIUtility.singleLineHeight);
        string header = GetHeader(choiceText);

        bool expanded = EditorGUI.Foldout(foldRect, property.isExpanded, header, true);
        property.isExpanded = expanded;

        if (!expanded)
        {
            EditorGUI.EndProperty();
            return;
        }

        float y = foldRect.yMax + Gap + Pad;

        float tH = EditorGUI.GetPropertyHeight(choiceText, true);
        EditorGUI.PropertyField(new Rect(pos.x, y, pos.width, tH),
            choiceText, new GUIContent("Choice Text"));
        y += tH + Gap;

        float rH = EditorGUI.GetPropertyHeight(responseSeq, true);
        EditorGUI.PropertyField(new Rect(pos.x, y, pos.width, rH),
            responseSeq, new GUIContent("Response Sequence"));
        y += rH + Gap;

        float mH = VariableModifierListDrawer.GetHeight(modifiers);
        VariableModifierListDrawer.Draw(new Rect(pos.x, y, pos.width, mH), modifiers);

        EditorGUI.EndProperty();
    }

    private static string GetHeader(SerializedProperty choiceText)
    {
        string s = choiceText != null ? choiceText.stringValue : null;
        if (string.IsNullOrWhiteSpace(s))
            return "Route Choice (sin texto)";
        return s.Replace("\r", " ").Replace("\n", " ").Trim();
    }
}