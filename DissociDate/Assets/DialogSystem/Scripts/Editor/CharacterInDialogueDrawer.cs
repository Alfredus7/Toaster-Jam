using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(CharacterInDialogue), true)]
public class CharacterInDialogueDrawer : PropertyDrawer
{
    private const float Gap = 4f;

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        => EditorGUIUtility.singleLineHeight;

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

        // Mantiene el "Element 0 / Element 1 / ..." a la izquierda,
        // igual que el drawer por defecto del array.
        Rect content = EditorGUI.PrefixLabel(pos, label);

        float halfW = (content.width - Gap) * 0.5f;

        EditorGUI.PropertyField(
            new Rect(content.x, content.y, halfW, content.height),
            charProp, GUIContent.none);

        DialogueTypeDrawer.DrawExpressionPopup(
            new Rect(content.x + halfW + Gap, content.y, halfW, content.height),
            exprProp,
            charProp.objectReferenceValue as DialogueCharacter);

        EditorGUI.EndProperty();
    }
}