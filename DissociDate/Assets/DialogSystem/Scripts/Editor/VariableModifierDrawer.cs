using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(VariableModifier))]
public class VariableModifierDrawer : PropertyDrawer
{
    internal const float BarW = 3f;
    internal const float OpW = 76f;
    internal const float AmountW = 54f;
    internal const float Gap = 4f;

    private static readonly GUIContent VariableContent = new("", "Variable to modify");
    private static readonly GUIContent OperationContent = new("", "Operation");
    private static readonly GUIContent AmountContent = new("", "Amount");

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
        Color barColor = DialogueDrawerUtility.GetOperationColor(op);

        EditorGUI.DrawRect(pos, Color.Lerp(DialogueDrawerUtility.ItemBg, barColor, 0.08f));
        EditorGUI.DrawRect(new Rect(pos.x, pos.y, BarW, pos.height), barColor);

        GetColumnRects(pos, out Rect varRect, out Rect opRect, out Rect amountRect);

        EditorGUI.PropertyField(varRect, varProp, VariableContent);
        EditorGUI.PropertyField(opRect, opProp, OperationContent);
        EditorGUI.PropertyField(amountRect, amountProp, AmountContent);

        EditorGUI.EndProperty();
    }

    /// <summary>Calcula las tres columnas de una fila de modifier.</summary>
    internal static void GetColumnRects(Rect row, out Rect varRect, out Rect opRect, out Rect amountRect)
    {
        float x = row.x + BarW + Gap;
        float totalW = Mathf.Max(0f, row.width - BarW - Gap);
        float varW = Mathf.Max(0f, totalW - OpW - AmountW - Gap * 2f);

        varRect = new Rect(x, row.y, varW, row.height);
        opRect = new Rect(x + varW + Gap, row.y, OpW, row.height);
        amountRect = new Rect(x + varW + Gap + OpW + Gap, row.y, AmountW, row.height);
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
    private const float ItemGap = 2f;
    private const float ColumnHeaderHeight = 14f;

    // ------------------------------------------------------------------
    //  ALTURA
    // ------------------------------------------------------------------
    public static float GetHeight(SerializedProperty modsProp)
    {
        if (modsProp == null) return 0f;

        float h = EditorGUIUtility.singleLineHeight + Gap;
        if (modsProp.arraySize > 0) h += ColumnHeaderHeight;

        for (int i = 0; i < modsProp.arraySize; i++)
        {
            var el = modsProp.GetArrayElementAtIndex(i);
            h += EditorGUI.GetPropertyHeight(el, true) + ItemGap;
        }

        h += Gap;
        return h;
    }

    // ------------------------------------------------------------------
    //  DIBUJO
    // ------------------------------------------------------------------
    public static void Draw(Rect pos, SerializedProperty modsProp, string label = "Modifiers")
    {
        if (modsProp == null) return;

        float y = pos.y;

        Rect headerRect = new(pos.x, y, pos.width, EditorGUIUtility.singleLineHeight);
        DialogueDrawerUtility.DrawListHeader(
            headerRect,
            label,
            modsProp.arraySize,
            out bool addClicked,
            out bool removeClicked);

        if (addClicked)
        {
            AddModifier(modsProp);
            return;
        }
        if (removeClicked)
        {
            DialogueDrawerUtility.RemoveLastElement(modsProp);
            GUI.changed = true;
            return;
        }

        y += EditorGUIUtility.singleLineHeight + Gap;

        if (modsProp.arraySize == 0)
            return;

        // ---- Cabecera de columnas ----
        Rect columnRect = new(pos.x, y, pos.width, ColumnHeaderHeight);
        VariableModifierDrawer.GetColumnRects(
            columnRect,
            out Rect varHeader,
            out Rect opHeader,
            out Rect amountHeader);

        EditorGUI.LabelField(varHeader, "Variable", DialogueDrawerUtility.TinyCaption);
        EditorGUI.LabelField(opHeader, "Operation", DialogueDrawerUtility.TinyCaption);
        EditorGUI.LabelField(amountHeader, "Amount", DialogueDrawerUtility.TinyCaption);
        y += ColumnHeaderHeight;

        // ---- Filas ----
        for (int i = 0; i < modsProp.arraySize; i++)
        {
            var el = modsProp.GetArrayElementAtIndex(i);
            float h = EditorGUI.GetPropertyHeight(el, true);
            EditorGUI.PropertyField(
                new Rect(pos.x, y, pos.width, h),
                el,
                GUIContent.none,
                true);
            y += h + ItemGap;
        }
    }

    // ------------------------------------------------------------------
    //  ADD / REMOVE
    // ------------------------------------------------------------------
    private static void AddModifier(SerializedProperty modsProp)
    {
        DialogueDrawerUtility.AddElement(modsProp, el =>
        {
            var variable = el.FindPropertyRelative("variable");
            if (variable != null) variable.objectReferenceValue = null;

            var operation = el.FindPropertyRelative("operation");
            if (operation != null) operation.enumValueIndex = (int)VariableOperation.Add;

            var amount = el.FindPropertyRelative("amount");
            if (amount != null) amount.intValue = 1;
        });
        GUI.changed = true;
    }
}
