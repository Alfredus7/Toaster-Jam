using UnityEditor;
using UnityEngine;

// ------------------------------------------------------------------
//  Helper compartido: dibuja un array InlineChoice[] / RouteChoice[]
//  con header + botones +/-, igual que VariableModifierListDrawer,
//  pero manteniendo el fondo gris tipo "array de Unity".
// ------------------------------------------------------------------
internal static class ChoiceListDrawer
{
    public const float Gap = 4f;
    public const float BtnW = 22f;
    public const float ItemGap = 2f;
    private const float InnerPad = 3f;

    // Color "gris" del contenedor de array de Unity.
    private static Color ArrayBgColor =>
        EditorGUIUtility.isProSkin
            ? new Color(0.22f, 0.22f, 0.22f, 1f)   // ~ #383838
            : new Color(0.76f, 0.76f, 0.76f, 1f);

    public static float GetHeight(SerializedProperty choicesProp)
    {
        if (choicesProp == null) return 0f;

        float h = InnerPad * 2;                               // padding superior + inferior
        h += EditorGUIUtility.singleLineHeight + Gap;         // header
        for (int i = 0; i < choicesProp.arraySize; i++)
        {
            var el = choicesProp.GetArrayElementAtIndex(i);
            h += EditorGUI.GetPropertyHeight(el, true) + ItemGap;
        }
        h += Gap;
        return h;
    }

    public static void Draw(Rect pos, SerializedProperty choicesProp, string label)
    {
        if (choicesProp == null) return;

        // ---- Fondo gris tipo array de Unity ----
        float fullH = GetHeight(choicesProp);
        EditorGUI.DrawRect(new Rect(pos.x, pos.y, pos.width, fullH), ArrayBgColor);

        // ---- Contenido con padding interior ----
        float contentX = pos.x + InnerPad;
        float contentW = pos.width - InnerPad * 2;
        float y = pos.y + InnerPad;

        // ---------- Header con label + contador + botones ----------
        Rect headerRect = new(contentX, y, contentW, EditorGUIUtility.singleLineHeight);
        float rightX = headerRect.xMax - BtnW * 2f - 4f;

        EditorGUI.LabelField(
            new Rect(headerRect.x, y, Mathf.Max(0f, rightX - headerRect.x), headerRect.height),
            $"{label} ({choicesProp.arraySize})",
            EditorStyles.boldLabel);

        if (GUI.Button(new Rect(rightX, y, BtnW, headerRect.height), "+"))
            AddChoice(choicesProp);

        using (new EditorGUI.DisabledScope(choicesProp.arraySize == 0))
        {
            if (GUI.Button(new Rect(rightX + BtnW + 4f, y, BtnW, headerRect.height), "-"))
                RemoveLast(choicesProp);
        }

        y += EditorGUIUtility.singleLineHeight + Gap;

        // ---------- Elementos ----------
        for (int i = 0; i < choicesProp.arraySize; i++)
        {
            var el = choicesProp.GetArrayElementAtIndex(i);
            float h = EditorGUI.GetPropertyHeight(el, true);
            EditorGUI.PropertyField(
                new Rect(contentX, y, contentW, h),
                el, GUIContent.none, true);
            y += h + ItemGap;
        }
    }

    private static void AddChoice(SerializedProperty choicesProp)
    {
        choicesProp.InsertArrayElementAtIndex(choicesProp.arraySize);
        choicesProp.serializedObject.ApplyModifiedProperties();
    }

    private static void RemoveLast(SerializedProperty choicesProp)
    {
        if (choicesProp.arraySize == 0) return;
        choicesProp.DeleteArrayElementAtIndex(choicesProp.arraySize - 1);
        choicesProp.serializedObject.ApplyModifiedProperties();
    }
}