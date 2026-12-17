using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(InlineChoice))]
public class InlineChoiceDrawer : PropertyDrawer
{
    private const float Gap = 4f;
    private const float Pad = 6f;
    private const float HeaderHeight = DialogueDrawerUtility.ChoiceHeaderHeight;
    private const float DragAreaWidth = 30f;
    private const float ResponseLabelHeight = 16f;
    private const float HintHeight = 22f;

    // ------------------------------------------------------------------
    //  ALTURA
    // ------------------------------------------------------------------
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        if (!property.isExpanded) return HeaderHeight;

        var choiceText = property.FindPropertyRelative("choiceText");
        var responseLines = property.FindPropertyRelative("responseLines");
        var modifiers = property.FindPropertyRelative("modifiers");

        float tH = choiceText != null ? EditorGUI.GetPropertyHeight(choiceText, true) : 0f;

        float h = HeaderHeight + Gap;
        h += tH + Gap;
        h += EditorGUIUtility.singleLineHeight + Gap; // header Response Lines

        if (responseLines == null || responseLines.arraySize == 0)
        {
            h += HintHeight + Gap;
        }
        else
        {
            for (int i = 0; i < responseLines.arraySize; i++)
            {
                var el = responseLines.GetArrayElementAtIndex(i);
                h += ResponseLabelHeight;
                h += EditorGUI.GetPropertyHeight(el, true) + Gap;
            }
        }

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
        var responseLines = property.FindPropertyRelative("responseLines");
        var modifiers = property.FindPropertyRelative("modifiers");

        int lineCount = responseLines?.arraySize ?? 0;
        int modCount = modifiers?.arraySize ?? 0;
        string summary = $"{lineCount} line{(lineCount == 1 ? "" : "s")}";
        if (modCount > 0) summary += $"  ·  {modCount} mod";

        Rect headerRect = new(pos.x, pos.y, pos.width, HeaderHeight);
        EditorGUI.DrawRect(headerRect, DialogueDrawerUtility.ItemHeaderBg);
        DialogueDrawerUtility.DrawAccent(headerRect, DialogueDrawerUtility.ChoiceAccent, 2f);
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
        string header = DialogueDrawerUtility.GetChoiceHeader(choiceText, "Inline Choice (no text)");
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

        // ---- Response Lines header ----
        Rect headerContentRect = new(pos.x, y, pos.width, lineH);
        DialogueDrawerUtility.DrawListHeader(
            headerContentRect,
            "Response Lines",
            lineCount,
            out bool addLine,
            out bool removeLine);

        if (addLine)
        {
            AddResponseLine(responseLines);
            EditorGUI.EndProperty();
            return;
        }
        if (removeLine)
        {
            DialogueDrawerUtility.RemoveLastElement(responseLines);
            GUI.changed = true;
            EditorGUI.EndProperty();
            return;
        }
        y += lineH + Gap;

        // ---- Response lines ----
        if (responseLines == null || responseLines.arraySize == 0)
        {
            DialogueDrawerUtility.DrawHint(
                new Rect(pos.x, y, pos.width, HintHeight),
                "No response lines yet. Press + to add one.");
            y += HintHeight + Gap;
        }
        else
        {
            for (int i = 0; i < responseLines.arraySize; i++)
            {
                var el = responseLines.GetArrayElementAtIndex(i);

                EditorGUI.LabelField(
                    new Rect(pos.x + 4f, y, Mathf.Max(0f, pos.width - 8f), ResponseLabelHeight),
                    $"Response {i + 1}",
                    DialogueDrawerUtility.SubHeader);
                y += ResponseLabelHeight;

                float h = EditorGUI.GetPropertyHeight(el, true);
                EditorGUI.PropertyField(
                    new Rect(pos.x, y, pos.width, h),
                    el,
                    GUIContent.none,
                    true);
                y += h + Gap;
            }
        }

        // ---- Modifiers ----
        float mH = VariableModifierListDrawer.GetHeight(modifiers);
        VariableModifierListDrawer.Draw(new Rect(pos.x, y, pos.width, mH), modifiers);

        EditorGUI.EndProperty();
    }

    // ------------------------------------------------------------------
    //  RESPONSE LINES
    // ------------------------------------------------------------------
    private static void AddResponseLine(SerializedProperty responseLines)
    {
        if (responseLines == null) return;

        DialogueDrawerUtility.AddElement(responseLines, el =>
        {
            el.managedReferenceValue = new DialogueLine();
        });
        responseLines.isExpanded = true;
        GUI.changed = true;
    }
}
