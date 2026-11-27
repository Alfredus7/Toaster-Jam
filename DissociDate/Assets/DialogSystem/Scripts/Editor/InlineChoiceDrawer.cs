using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(InlineChoice))]
public class InlineChoiceDrawer : PropertyDrawer
{
    private const float Gap = 4f;
    private const float Pad = 4f;
    private const float BtnW = 22f;

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        // Header siempre visible (foldout con el texto del choice)
        float headerH = EditorGUIUtility.singleLineHeight;
        if (!property.isExpanded) return headerH;

        var choiceText = property.FindPropertyRelative("choiceText");
        var responseLines = property.FindPropertyRelative("responseLines");
        var modifiers = property.FindPropertyRelative("modifiers");

        float h = headerH + Gap + Pad;
        h += EditorGUI.GetPropertyHeight(choiceText, true) + Gap;
        h += EditorGUIUtility.singleLineHeight + Gap;   // header Response Lines

        if (responseLines != null)
        {
            for (int i = 0; i < responseLines.arraySize; i++)
            {
                var el = responseLines.GetArrayElementAtIndex(i);
                h += EditorGUIUtility.singleLineHeight + 2;         // "[i] Line"
                h += EditorGUI.GetPropertyHeight(el, true) + Gap;
            }
        }

        h += VariableModifierListDrawer.GetHeight(modifiers);
        h += Pad;
        return h;
    }

    public override void OnGUI(Rect pos, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(pos, label, property);

        var choiceText = property.FindPropertyRelative("choiceText");
        var responseLines = property.FindPropertyRelative("responseLines");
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

        // choiceText
        float tH = EditorGUI.GetPropertyHeight(choiceText, true);
        EditorGUI.PropertyField(new Rect(pos.x, y, pos.width, tH),
            choiceText, new GUIContent("Choice Text"));
        y += tH + Gap;

        // Header Response Lines (+/-)
        Rect headerRect = new(pos.x, y, pos.width, EditorGUIUtility.singleLineHeight);
        float rightX = headerRect.xMax - BtnW * 2 - 4f;

        EditorGUI.LabelField(
            new Rect(headerRect.x, y, rightX - headerRect.x, headerRect.height),
            $"Response Lines ({responseLines.arraySize})",
            EditorStyles.boldLabel);

        if (GUI.Button(new Rect(rightX, y, BtnW, headerRect.height), "+"))
            AddResponseLine(responseLines);

        using (new EditorGUI.DisabledScope(responseLines.arraySize == 0))
        {
            if (GUI.Button(new Rect(rightX + BtnW + 4, y, BtnW, headerRect.height), "-"))
                RemoveLast(responseLines);
        }
        y += EditorGUIUtility.singleLineHeight + Gap;

        // Response lines
        for (int i = 0; i < responseLines.arraySize; i++)
        {
            var el = responseLines.GetArrayElementAtIndex(i);

            Rect labelRect = new(pos.x, y, pos.width, EditorGUIUtility.singleLineHeight);
            EditorGUI.LabelField(labelRect, $"[{i}]   Line", EditorStyles.boldLabel);
            y += EditorGUIUtility.singleLineHeight + 2;

            float h = EditorGUI.GetPropertyHeight(el, true);
            EditorGUI.PropertyField(new Rect(pos.x, y, pos.width, h),
                el, GUIContent.none, true);
            y += h + Gap;
        }

        // Modifiers
        float mH = VariableModifierListDrawer.GetHeight(modifiers);
        VariableModifierListDrawer.Draw(new Rect(pos.x, y, pos.width, mH), modifiers);

        EditorGUI.EndProperty();
    }

    private static string GetHeader(SerializedProperty choiceText)
    {
        string s = choiceText != null ? choiceText.stringValue : null;
        if (string.IsNullOrWhiteSpace(s))
            return "Inline Choice (sin texto)";
        // Una sola línea, sin saltos de carro
        return s.Replace("\r", " ").Replace("\n", " ").Trim();
    }

    private static void AddResponseLine(SerializedProperty responseLines)
    {
        responseLines.InsertArrayElementAtIndex(responseLines.arraySize);
        var el = responseLines.GetArrayElementAtIndex(responseLines.arraySize - 1);
        el.managedReferenceValue = new DialogueLine();
        responseLines.serializedObject.ApplyModifiedProperties();
    }

    private static void RemoveLast(SerializedProperty responseLines)
    {
        if (responseLines.arraySize == 0) return;
        responseLines.DeleteArrayElementAtIndex(responseLines.arraySize - 1);
        responseLines.serializedObject.ApplyModifiedProperties();
    }
}