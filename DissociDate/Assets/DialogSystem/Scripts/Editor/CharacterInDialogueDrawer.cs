using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(CharacterInDialogue), true)]
public class CharacterInDialogueDrawer : PropertyDrawer
{
    private const float Gap = 4f;
    private const float VerticalPad = 2f;
    private const float AccentW = 2f;
    private const float LeftMargin = 2f;
    private const float RowInsetY = 1f;

    private static readonly GUIContent CharacterContent = new("", "Character");

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        => EditorGUIUtility.singleLineHeight + VerticalPad * 2f;

    public override void OnGUI(Rect pos, SerializedProperty property, GUIContent label)
    {
        var charProp = property.FindPropertyRelative("character");
        var exprProp = property.FindPropertyRelative("expression");

        // Fallback defensivo: si cambia la estructura, usa el drawer por defecto.
        if (charProp == null || exprProp == null)
        {
            EditorGUI.PropertyField(pos, property, label, true);
            return;
        }

        EditorGUI.BeginProperty(pos, label, property);

        var expr = (DialogueExpression)exprProp.enumValueIndex;
        Color accent = DialogueExpressionHelper.GetColor(expr);

        // Deja libre el gutter izquierdo del array (handle de arrastre/foldout).
        Rect rowRect = new(
            pos.x + LeftMargin,
            pos.y + RowInsetY,
            Mathf.Max(0f, pos.width - LeftMargin),
            Mathf.Max(0f, pos.height - RowInsetY * 2f));

        EditorGUI.DrawRect(rowRect, DialogueDrawerUtility.ItemBg);
        EditorGUI.DrawRect(new Rect(rowRect.x, rowRect.y, AccentW, rowRect.height), accent);

        // Deja aire entre la barra de color y la etiqueta "Character N".
        const float labelInset = AccentW + 3f;
        Rect labelRect = new(
            rowRect.x + labelInset,
            rowRect.y,
            Mathf.Max(0f, rowRect.width - labelInset),
            rowRect.height);

        Rect content = EditorGUI.PrefixLabel(labelRect, new GUIContent(GetElementLabel(property)));
        float fieldY = rowRect.y + VerticalPad;
        float fieldH = EditorGUIUtility.singleLineHeight;
        float halfW = Mathf.Max(0f, (content.width - Gap) * 0.5f);

        EditorGUI.PropertyField(
            new Rect(content.x, fieldY, halfW, fieldH),
            charProp,
            CharacterContent);

        DialogueDrawerUtility.DrawExpressionPopup(
            new Rect(content.x + halfW + Gap, fieldY, halfW, fieldH),
            exprProp,
            charProp.objectReferenceValue as DialogueCharacter);

        EditorGUI.EndProperty();
    }

    private static string GetElementLabel(SerializedProperty property)
    {
        int index = GetArrayIndex(property);
        return index >= 0 ? $"Character {index + 1}" : "Character";
    }

    private static int GetArrayIndex(SerializedProperty property)
    {
        const string marker = ".Array.data[";
        string path = property.propertyPath;
        int start = path.LastIndexOf(marker, System.StringComparison.Ordinal);
        if (start < 0) return -1;

        start += marker.Length;
        int end = path.IndexOf(']', start);
        if (end <= start) return -1;

        return int.TryParse(path.Substring(start, end - start), out int index)
            ? index
            : -1;
    }
}
