using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(RouteChoice))]
public class RouteChoiceDrawer : PropertyDrawer
{
    private const float Gap = 4f;
    private const float Pad = 6f;
    private const float HeaderHeight = DialogueDrawerUtility.ChoiceHeaderHeight;
    private const float DragAreaWidth = 30f;
    private const float HintHeight = 22f;

    // ------------------------------------------------------------------
    //  ALTURA
    // ------------------------------------------------------------------
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        if (!property.isExpanded) return HeaderHeight;

        var choiceText = property.FindPropertyRelative("choiceText");
        var responseSeq = property.FindPropertyRelative("responseSequence");
        var modifiers = property.FindPropertyRelative("modifiers");

        float tH = choiceText != null ? EditorGUI.GetPropertyHeight(choiceText, true) : 0f;
        float rH = responseSeq != null ? EditorGUI.GetPropertyHeight(responseSeq, true) : 0f;
        bool emptySeq = responseSeq == null || responseSeq.objectReferenceValue == null;

        float h = HeaderHeight + Gap;
        h += tH + Gap;
        if (responseSeq != null) h += rH + Gap;
        if (emptySeq) h += HintHeight + Gap;
        h += VariableModifierListDrawer.GetHeight(modifiers);
        h += Pad;
        return h;
    }

    // ------------------------------------------------------------------
    //  GUI
    // ------------------------------------------------------------------
    public override void OnGUI(Rect pos, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(pos, label, property);

        EditorGUI.DrawRect(pos, DialogueDrawerUtility.ItemBg);
        DialogueDrawerUtility.DrawBorder(pos, DialogueDrawerUtility.BorderColor);

        var choiceText = property.FindPropertyRelative("choiceText");
        var responseSeq = property.FindPropertyRelative("responseSequence");
        var modifiers = property.FindPropertyRelative("modifiers");

        var seq = responseSeq?.objectReferenceValue as DialogueSequence;
        int modCount = modifiers?.arraySize ?? 0;
        string summary = seq != null
            ? $"→ {DialogueDrawerUtility.Truncate(seq.name, 24)}"
            : "→ (none)";
        if (modCount > 0) summary += $"  ·  {modCount} mod";

        Rect headerRect = new(pos.x, pos.y, pos.width, HeaderHeight);
        EditorGUI.DrawRect(headerRect, DialogueDrawerUtility.ItemHeaderBg);
        DialogueDrawerUtility.DrawAccent(headerRect, DialogueDrawerUtility.RouteAccent, 2f);
        EditorGUI.DrawRect(
            new Rect(headerRect.x, headerRect.yMax - 1f, headerRect.width, 1f),
            DialogueDrawerUtility.Separator);

        float lineH = EditorGUIUtility.singleLineHeight;
        float summaryW = DialogueDrawerUtility.Mini.CalcSize(new GUIContent(summary)).x;
        float foldWidth = Mathf.Max(0f, headerRect.width - summaryW - DragAreaWidth - 12f);

        Rect foldRect = new(
            headerRect.x + DragAreaWidth,
            headerRect.y + (HeaderHeight - lineH) * 0.5f,
            foldWidth,
            lineH);
        string header = DialogueDrawerUtility.GetChoiceHeader(choiceText, "Route Choice (no text)");
        bool expanded = EditorGUI.Foldout(foldRect, property.isExpanded, header, true);
        property.isExpanded = expanded;

        EditorGUI.LabelField(
            new Rect(headerRect.xMax - summaryW - 6f, headerRect.y, summaryW, HeaderHeight),
            summary,
            DialogueDrawerUtility.Mini);

        if (!expanded)
        {
            EditorGUI.EndProperty();
            return;
        }

        float y = headerRect.yMax + Gap;

        // ---- Choice Text ----
        if (choiceText != null)
        {
            float tH = EditorGUI.GetPropertyHeight(choiceText, true);
            EditorGUI.PropertyField(
                new Rect(pos.x, y, pos.width, tH),
                choiceText,
                new GUIContent("Choice Text"));
            y += tH + Gap;
        }

        // ---- Response Sequence ----
        if (responseSeq != null)
        {
            float rH = EditorGUI.GetPropertyHeight(responseSeq, true);
            EditorGUI.PropertyField(
                new Rect(pos.x, y, pos.width, rH),
                responseSeq,
                new GUIContent("Response Sequence"));
            y += rH + Gap;
        }

        if (responseSeq == null || responseSeq.objectReferenceValue == null)
        {
            DialogueDrawerUtility.DrawHint(
                new Rect(pos.x, y, pos.width, HintHeight),
                "Optional: if empty, the dialogue continues after this choice.");
            y += HintHeight + Gap;
        }

        // ---- Modifiers ----
        float mH = VariableModifierListDrawer.GetHeight(modifiers);
        VariableModifierListDrawer.Draw(new Rect(pos.x, y, pos.width, mH), modifiers);

        EditorGUI.EndProperty();
    }
}
