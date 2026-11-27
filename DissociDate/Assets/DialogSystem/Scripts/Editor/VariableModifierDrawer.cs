using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(VariableModifier))]
public class VariableModifierDrawer : PropertyDrawer
{
    private const float BarW = 3f;
    private const float OpW = 78f;
    private const float AmountW = 56f;
    private const float Gap = 4f;

    private static readonly Color RowBg = new(0.13f, 0.13f, 0.13f, 1f);
    private static readonly Color ModAddColor = new(0.55f, 0.90f, 0.55f, 1f);
    private static readonly Color ModSubColor = new(0.95f, 0.55f, 0.55f, 1f);
    private static readonly Color ModSetColor = new(0.55f, 0.75f, 0.95f, 1f);

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        => EditorGUIUtility.singleLineHeight;

    public override void OnGUI(Rect pos, SerializedProperty property, GUIContent label)
    {
        var varProp = property.FindPropertyRelative("variable");
        var opProp = property.FindPropertyRelative("operation");
        var amountProp = property.FindPropertyRelative("amount");

        // Fallback defensivo si cambia la estructura.
        if (varProp == null || opProp == null || amountProp == null)
        {
            EditorGUI.PropertyField(pos, property, label, true);
            return;
        }

        EditorGUI.BeginProperty(pos, label, property);

        var op = (VariableOperation)opProp.enumValueIndex;
        Color barColor = op switch
        {
            VariableOperation.Add => ModAddColor,
            VariableOperation.Subtract => ModSubColor,
            VariableOperation.Set => ModSetColor,
            _ => Color.gray
        };

        EditorGUI.DrawRect(pos, RowBg);
        EditorGUI.DrawRect(new Rect(pos.x, pos.y, BarW, pos.height), barColor);

        float x = pos.x + BarW + Gap;
        float totalW = pos.width - BarW - Gap;
        float varW = totalW - OpW - AmountW - Gap * 2;

        EditorGUI.PropertyField(
            new Rect(x, pos.y, varW, pos.height),
            varProp, GUIContent.none);

        EditorGUI.PropertyField(
            new Rect(x + varW + Gap, pos.y, OpW, pos.height),
            opProp, GUIContent.none);

        EditorGUI.PropertyField(
            new Rect(x + varW + Gap + OpW + Gap, pos.y, AmountW, pos.height),
            amountProp, GUIContent.none);

        EditorGUI.EndProperty();
    }
}

// ------------------------------------------------------------------
//  Helper compartido: dibuja un array VariableModifier[] con header
//  y botones +/-, igual que InlineChoiceDrawer hace con responseLines.
// ------------------------------------------------------------------
internal static class VariableModifierListDrawer
{
    public const float Gap = 4f;
    public const float BtnW = 22f;

    public static float GetHeight(SerializedProperty modsProp)
    {
        if (modsProp == null) return 0f;
        float h = EditorGUIUtility.singleLineHeight + Gap;   // header
        for (int i = 0; i < modsProp.arraySize; i++)
        {
            var el = modsProp.GetArrayElementAtIndex(i);
            h += EditorGUI.GetPropertyHeight(el, true) + 2;
        }
        h += Gap;
        return h;
    }

    public static void Draw(Rect pos, SerializedProperty modsProp, string label = "Modifiers")
    {
        if (modsProp == null) return;

        float y = pos.y;

        Rect headerRect = new(pos.x, y, pos.width, EditorGUIUtility.singleLineHeight);
        float rightX = headerRect.xMax - BtnW * 2 - 4f;

        EditorGUI.LabelField(
            new Rect(headerRect.x, y, rightX - headerRect.x, headerRect.height),
            $"{label} ({modsProp.arraySize})",
            EditorStyles.boldLabel);

        if (GUI.Button(new Rect(rightX, y, BtnW, headerRect.height), "+"))
            AddModifier(modsProp);

        using (new EditorGUI.DisabledScope(modsProp.arraySize == 0))
        {
            if (GUI.Button(new Rect(rightX + BtnW + 4, y, BtnW, headerRect.height), "-"))
                RemoveLast(modsProp);
        }

        y += EditorGUIUtility.singleLineHeight + Gap;

        for (int i = 0; i < modsProp.arraySize; i++)
        {
            var el = modsProp.GetArrayElementAtIndex(i);
            float h = EditorGUI.GetPropertyHeight(el, true);
            EditorGUI.PropertyField(new Rect(pos.x, y, pos.width, h), el, GUIContent.none, true);
            y += h + 2;
        }
    }

    private static void AddModifier(SerializedProperty modsProp)
    {
        modsProp.InsertArrayElementAtIndex(modsProp.arraySize);
        modsProp.serializedObject.ApplyModifiedProperties();
    }

    private static void RemoveLast(SerializedProperty modsProp)
    {
        if (modsProp.arraySize == 0) return;
        modsProp.DeleteArrayElementAtIndex(modsProp.arraySize - 1);
        modsProp.serializedObject.ApplyModifiedProperties();
    }
}