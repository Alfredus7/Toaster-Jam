using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(DialogueType), true)]
public class DialogueTypeDrawer : PropertyDrawer
{
    private const float PortraitSize = 64f;
    private const float MiniPortraitSize = 32f;
    private const float MiniGap = 4f;
    private const float Gap = 4f;
    private const float Padding = 6f;
    private const float MinTextHeight = 48f;
    private const float TextHeaderHeight = 14f;
    private const float TypeBarWidth = 3f;
    private const float TypeLabelH = 14f;
    private const float ChangeBtnWidth = 82f;
    private const float EmptyEventHelpHeight = 44f;

    // ------------------------------------------------------------------
    //  ALTURAS
    // ------------------------------------------------------------------
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        if (property.propertyType != SerializedPropertyType.ManagedReference)
            return GetCompactHeight(property);

        if (property.managedReferenceValue is not DialogueType node)
            return EditorGUIUtility.singleLineHeight + 8f;

        return node switch

        {
            ChoiceDialog => GetChoiceBlockHeight(property),
            ChoiceRoute => GetChoiceBlockHeight(property),
            DialogueLine => GetLineHeight(property),
            EventDialog => GetEventDialogHeight(property),
            _ => EditorGUIUtility.singleLineHeight
        };
    }

    private float GetLineHeight(SerializedProperty property)
    {
        var textProp = property.FindPropertyRelative("text");
        var charsProp = property.FindPropertyRelative("characters");

        string text = textProp?.stringValue ?? "";
        float textH = Mathf.Max(
            EditorGUIUtility.singleLineHeight * CountLines(text) + Padding * 2f,
            MinTextHeight);

        float charsH = charsProp != null
            ? EditorGUI.GetPropertyHeight(charsProp, true)
            : 0f;

        return Padding * 2f
             + PortraitSize
             + Gap
             + MiniPortraitSize
             + Gap
             + TextHeaderHeight
             + 2f
             + textH
             + (charsProp != null ? Gap + charsH : 0f);
    }

    private float GetChoiceBlockHeight(SerializedProperty property)
    {
        var choicesProp = property.FindPropertyRelative("choices");

        float choicesH = choicesProp != null
            ? ChoiceListDrawer.GetHeight(choicesProp)
            : EditorGUIUtility.singleLineHeight;

        float previewH = GetModifierPreviewHeight(choicesProp);
        return Padding * 2f + choicesH + previewH;
    }

    private float GetEventDialogHeight(SerializedProperty property)
    {
        var evtProp = property.FindPropertyRelative("dialogueEvent");
        float lineH = EditorGUIUtility.singleLineHeight;

        float contentH = (evtProp == null || evtProp.managedReferenceValue == null)
            ? EmptyEventHelpHeight
            : GetManagedRefFieldsHeight(evtProp);

        return Padding * 2f + lineH + Gap + contentH;
    }

    private static float GetManagedRefFieldsHeight(SerializedProperty managedRefProp)
    {
        if (managedRefProp == null || managedRefProp.managedReferenceValue == null)
            return 0f;

        var it = managedRefProp.Copy();
        var end = it.GetEndProperty();
        bool enterChildren = true;
        float total = 0f;
        bool first = true;

        while (it.NextVisible(enterChildren) && !SerializedProperty.EqualContents(it, end))
        {
            if (!first) total += Gap;
            total += EditorGUI.GetPropertyHeight(it, true);
            first = false;
            enterChildren = false;
        }
        return total;
    }

    private float GetCompactHeight(SerializedProperty property)
    {
        float total = 0f;
        var it = property.Copy();
        var end = it.GetEndProperty();
        bool enterChildren = true;
        while (it.NextVisible(enterChildren) && !SerializedProperty.EqualContents(it, end))
        {
            total += EditorGUI.GetPropertyHeight(it, true) + Gap;
            enterChildren = false;
        }
        return Mathf.Max(total, EditorGUIUtility.singleLineHeight);
    }

    // ------------------------------------------------------------------
    //  GUI
    // ------------------------------------------------------------------
    public override void OnGUI(Rect pos, SerializedProperty property, GUIContent label)
    {
        if (property.propertyType != SerializedPropertyType.ManagedReference)
        {
            DrawCompact(pos, property);
            return;
        }

        if (property.managedReferenceValue is not DialogueType node)
        {
            DrawMissingType(pos);
            return;
        }

        EditorGUI.BeginProperty(pos, label, property);
        EditorGUI.DrawRect(pos, DialogueDrawerUtility.PanelBg);

        switch (node)
        {
            case ChoiceDialog: DrawChoiceBlock(pos, property, false); break;
            case ChoiceRoute: DrawChoiceBlock(pos, property, true); break;
            case DialogueLine line: DrawDialogueLineBlock(pos, property, line); break;
            case EventDialog: DrawEventDialogBlock(pos, property); break;
        }

        EditorGUI.EndProperty();
    }

    // ------------------------------------------------------------------
    //  EVENT DIALOG
    // ------------------------------------------------------------------
    private void DrawEventDialogBlock(Rect pos, SerializedProperty property)
    {
        EditorGUI.DrawRect(new Rect(pos.x, pos.y, TypeBarWidth, pos.height), DialogueDrawerUtility.EventAccent);

        pos.x += TypeBarWidth + Padding;
        pos.width -= TypeBarWidth + Padding * 2f;
        pos.y += Padding;
        pos.height -= Padding * 2f;

        var evtProp = property.FindPropertyRelative("dialogueEvent");
        float lineH = EditorGUIUtility.singleLineHeight;

        Rect headerRect = new(pos.x, pos.y, pos.width, lineH);
        string typeName = evtProp?.managedReferenceValue?.GetType().Name ?? "(no event)";

        EditorGUI.LabelField(
            new Rect(headerRect.x, headerRect.y,
                     Mathf.Max(0f, headerRect.width - ChangeBtnWidth - Gap), headerRect.height),
            $"Event: {typeName}",
            DialogueDrawerUtility.FoldoutLabel);

        if (GUI.Button(
            new Rect(headerRect.xMax - ChangeBtnWidth, headerRect.y, ChangeBtnWidth, headerRect.height),
            new GUIContent("Change...", "Choose event type")))
        {
            ShowEventTypeMenu(evtProp);
        }

        EditorGUI.DrawRect(
            new Rect(pos.x, headerRect.yMax + 1f, pos.width, 1f),
            DialogueDrawerUtility.Separator);

        float contentY = headerRect.yMax + Gap;
        float contentH = pos.yMax - contentY;
        if (contentH <= 0f) return;

        Rect contentRect = new(pos.x, contentY, pos.width, contentH);

        if (evtProp == null || evtProp.managedReferenceValue == null)
        {
            EditorGUI.HelpBox(contentRect,
                "No event assigned. Use 'Change...' to choose one.",
                MessageType.Warning);
            return;
        }

        DrawManagedRefFields(contentRect, evtProp);
    }

    private static void DrawManagedRefFields(Rect rect, SerializedProperty managedRefProp)
    {
        if (managedRefProp == null || managedRefProp.managedReferenceValue == null) return;

        var it = managedRefProp.Copy();
        var end = it.GetEndProperty();
        bool enterChildren = true;
        float y = rect.y;

        while (it.NextVisible(enterChildren) && !SerializedProperty.EqualContents(it, end))
        {
            float h = EditorGUI.GetPropertyHeight(it, true);
            if (y + h > rect.yMax + 0.5f) break;
            EditorGUI.PropertyField(new Rect(rect.x, y, rect.width, h), it, true);
            y += h + Gap;
            enterChildren = false;
        }
    }

    private static void ShowEventTypeMenu(SerializedProperty evtProp)
    {
        if (evtProp == null) return;

        var menu = new GenericMenu();
        var currentType = evtProp.managedReferenceValue?.GetType();

        foreach (var t in UnityEditor.TypeCache.GetTypesDerivedFrom<DialogueEvent>())
        {
            if (t.IsAbstract || t.IsGenericTypeDefinition) continue;
            var captured = t;
            menu.AddItem(new GUIContent(t.Name), currentType == t, () =>
            {
                evtProp.managedReferenceValue = System.Activator.CreateInstance(captured);
                evtProp.serializedObject.ApplyModifiedProperties();
            });
        }

        menu.ShowAsContext();
    }

    // ------------------------------------------------------------------
    //  DIALOGUE LINE
    // ------------------------------------------------------------------
    private void DrawDialogueLineBlock(Rect pos, SerializedProperty property, DialogueLine node)
    {
        EditorGUI.DrawRect(new Rect(pos.x, pos.y, TypeBarWidth, pos.height), DialogueDrawerUtility.LineAccent);

        pos.x += TypeBarWidth + Padding;
        pos.width -= TypeBarWidth + Padding * 2f;
        pos.y += Padding;
        pos.height -= Padding * 2f;

        var charsProp = property.FindPropertyRelative("characters");
        var speakerProp = property.FindPropertyRelative("speakerIndex");
        var textProp = property.FindPropertyRelative("text");

        if (charsProp != null)
            SerializedReferenceClonerDrawer.FixDuplicateReferences(charsProp);

        int charsCount = charsProp?.arraySize ?? 0;
        int rawSpeaker = speakerProp?.intValue ?? -1;
        int speakerIdx = (rawSpeaker >= 0 && rawSpeaker < charsCount) ? rawSpeaker : -1;

        CharacterInDialogue speaker = null;
        SerializedProperty speakerEl = null;
        if (speakerIdx >= 0 && charsProp != null && charsProp.arraySize > speakerIdx)
        {
            speakerEl = charsProp.GetArrayElementAtIndex(speakerIdx);
            if (node?.characters != null && speakerIdx < node.characters.Length)
                speaker = node.characters[speakerIdx];
        }

        var character = speaker?.character;
        var expression = speaker?.expression ?? DialogueExpression.Neutral;
        var exprProp = speakerEl?.FindPropertyRelative("expression");

        float lineH = EditorGUIUtility.singleLineHeight;

        // ---- Retrato ----
        Rect portraitRect = new(pos.x, pos.y, PortraitSize, PortraitSize);
        DialogueDrawerUtility.DrawSprite(
            portraitRect,
            character != null ? character.GetPortrait(expression) : null,
            Color.white,
            true);
        DialogueDrawerUtility.DrawBorder(portraitRect, DialogueDrawerUtility.BorderColor);
        DrawTypeLabel(portraitRect, "Line");

        // ---- Columna derecha: hablante + expresión ----
        float rightX = pos.x + PortraitSize + Gap;
        float rightW = Mathf.Max(0f, pos.width - PortraitSize - Gap);

        EditorGUI.LabelField(new Rect(rightX, pos.y, rightW, 12f), "SPEAKER", DialogueDrawerUtility.TinyCaption);

        string speakerName = character != null
            ? (string.IsNullOrEmpty(character.characterName) ? character.name : character.characterName)
            : "No speaker";
        EditorGUI.LabelField(
            new Rect(rightX, pos.y + 12f, rightW, lineH),
            speakerName,
            DialogueDrawerUtility.FoldoutLabel);

        Rect exprRect = new(rightX, pos.y + 12f + lineH + 2f, rightW, lineH);
        if (exprProp != null && character != null)
            DialogueDrawerUtility.DrawExpressionPopup(exprRect, exprProp, character);
        else
            EditorGUI.LabelField(exprRect, "Add a character to choose expression", DialogueDrawerUtility.Mini);

        // ---- Fila de miniaturas de hablantes ----
        float thumbsY = pos.y + PortraitSize + Gap;
        Rect thumbsRect = new(pos.x, thumbsY, pos.width, MiniPortraitSize);
        DrawSpeakerThumbnails(thumbsRect, charsProp, speakerProp, speakerIdx);

        // ---- Texto ----
        string rawText = textProp?.stringValue ?? "";
        float textHeaderY = thumbsY + MiniPortraitSize + Gap;
        Rect textHeaderRect = new(pos.x, textHeaderY, pos.width, TextHeaderHeight);
        EditorGUI.LabelField(textHeaderRect, "TEXT", DialogueDrawerUtility.TinyCaption);

        if (!string.IsNullOrEmpty(rawText))
        {
            int words = CountWords(rawText);
            string stats = $"{words} word{(words == 1 ? "" : "s")} · {rawText.Length} chars";
            EditorGUI.LabelField(
                new Rect(pos.x + 36f, textHeaderRect.y, Mathf.Max(0f, pos.width - 36f), textHeaderRect.height),
                stats,
                DialogueDrawerUtility.Mini);
        }
        else
        {
            EditorGUI.LabelField(
                new Rect(pos.x + 36f, textHeaderRect.y, Mathf.Max(0f, pos.width - 36f), textHeaderRect.height),
                "Empty line",
                DialogueDrawerUtility.Mini);
        }

        float textY = textHeaderY + TextHeaderHeight + 2f;
        float textH = Mathf.Max(
            lineH * CountLines(rawText) + Padding * 2f,
            MinTextHeight);
        if (textProp != null)
        {
            EditorGUI.PropertyField(
                new Rect(pos.x, textY, pos.width, textH),
                textProp,
                GUIContent.none);
        }

        // ---- Array de personajes ----
        if (charsProp != null)
        {
            float arrY = textY + textH + Gap;
            float arrH = pos.yMax - arrY;
            if (arrH > 0f)
            {
                EditorGUI.PropertyField(
                    new Rect(pos.x, arrY, pos.width, arrH),
                    charsProp,
                    new GUIContent("Characters"),
                    true);
            }
        }
    }

    // ------------------------------------------------------------------
    //  MINIATURAS
    // ------------------------------------------------------------------
    private static void DrawSpeakerThumbnails(
        Rect rowRect,
        SerializedProperty charsProp,
        SerializedProperty speakerProp,
        int speakerIdx)
    {
        int count = charsProp?.arraySize ?? 0;
        float x = rowRect.x;

        // NONE
        Rect noneRect = new(x, rowRect.y, MiniPortraitSize, MiniPortraitSize);
        DrawNoneThumbnail(noneRect);
        if (speakerIdx == -1) DialogueDrawerUtility.DrawOutline(noneRect, DialogueDrawerUtility.SpeakerOutlineColor, 2f);
        else if (noneRect.Contains(Event.current.mousePosition))
            DialogueDrawerUtility.DrawOutline(noneRect, DialogueDrawerUtility.HoverOutlineColor, 1f);

        GUI.Label(noneRect, "NONE", DialogueDrawerUtility.CenteredMiniBold);
        if (GUI.Button(noneRect, new GUIContent("", "No speaker"), GUIStyle.none))
        {
            if (speakerProp != null) speakerProp.intValue = -1;
            GUI.changed = true;
        }
        EditorGUIUtility.AddCursorRect(noneRect, MouseCursor.Link);
        x += MiniPortraitSize + MiniGap;

        // Personajes
        for (int i = 0; i < count; i++)
        {
            var el = charsProp.GetArrayElementAtIndex(i);
            var charP = el.FindPropertyRelative("character");
            var exprP = el.FindPropertyRelative("expression");

            var ch = charP?.objectReferenceValue as DialogueCharacter;
            var expr = exprP != null ? (DialogueExpression)exprP.enumValueIndex : DialogueExpression.Neutral;
            var sprite = ch != null ? ch.GetPortrait(expr) : null;
            string name = ch != null
                ? (string.IsNullOrEmpty(ch.characterName) ? ch.name : ch.characterName)
                : "(empty)";

            Rect r = new(x, rowRect.y, MiniPortraitSize, MiniPortraitSize);
            DialogueDrawerUtility.DrawSprite(r, sprite, (i == speakerIdx) ? Color.white : DialogueDrawerUtility.NonSpeakerTint);

            if (i == speakerIdx)
                DialogueDrawerUtility.DrawOutline(r, DialogueDrawerUtility.SpeakerOutlineColor, 2f);
            else if (r.Contains(Event.current.mousePosition))
                DialogueDrawerUtility.DrawOutline(r, DialogueDrawerUtility.HoverOutlineColor, 1f);

            if (GUI.Button(r, new GUIContent("", $"[{i}] {name} · {expr}"), GUIStyle.none))
            {
                if (speakerProp != null) speakerProp.intValue = i;
                GUI.changed = true;
            }
            EditorGUIUtility.AddCursorRect(r, MouseCursor.Link);
            x += MiniPortraitSize + MiniGap;
        }

        // Añadir personaje rápido
        if (charsProp != null && x + DialogueDrawerUtility.MiniButtonWidth <= rowRect.xMax)
        {
            Rect addRect = new(
                x,
                rowRect.y + (MiniPortraitSize - 18f) * 0.5f,
                DialogueDrawerUtility.MiniButtonWidth,
                18f);

            if (GUI.Button(addRect, new GUIContent("+", "Add character"), EditorStyles.miniButton))
            {
                DialogueDrawerUtility.AddElement(charsProp, el =>
                {
                    var c = el.FindPropertyRelative("character");
                    if (c != null) c.objectReferenceValue = null;
                    var e = el.FindPropertyRelative("expression");
                    if (e != null) e.enumValueIndex = (int)DialogueExpression.Neutral;
                });
                charsProp.isExpanded = true;
                GUI.changed = true;
            }
        }
    }

    private static void DrawNoneThumbnail(Rect rect)
    {
        EditorGUI.DrawRect(rect, new Color(0.13f, 0.13f, 0.14f, 1f));
        DialogueDrawerUtility.DrawBorder(rect, DialogueDrawerUtility.BorderColor);
    }

    // ------------------------------------------------------------------
    //  CHOICE
    // ------------------------------------------------------------------
    private void DrawChoiceBlock(Rect pos, SerializedProperty property, bool isRoute)
    {
        Color barColor = isRoute ? DialogueDrawerUtility.RouteAccent : DialogueDrawerUtility.ChoiceAccent;
        EditorGUI.DrawRect(new Rect(pos.x, pos.y, TypeBarWidth, pos.height), barColor);

        pos.x += TypeBarWidth + Padding;
        pos.width -= TypeBarWidth + Padding * 2f;
        pos.y += Padding;
        pos.height -= Padding * 2f;

        var choicesProp = property.FindPropertyRelative("choices");
        if (choicesProp == null) return;

        SerializedReferenceClonerDrawer.FixDuplicateReferences(choicesProp);

        float choicesH = ChoiceListDrawer.GetHeight(choicesProp);
        ChoiceListDrawer.Draw(
            new Rect(pos.x, pos.y, pos.width, choicesH),
            choicesProp,
            isRoute ? "Routes" : "Choices",
            isRoute);

        float previewY = pos.y + choicesH + 4f;
        float previewH = pos.yMax - previewY;
        if (previewH > 0f)
            DrawModifierPreview(new Rect(pos.x, previewY, pos.width, previewH), choicesProp);
    }

    private static float GetModifierPreviewHeight(SerializedProperty choicesProp)
    {
        int lines = CountModifierLines(choicesProp);
        if (lines == 0) return 0f;
        return 4f + EditorGUIUtility.singleLineHeight * lines;
    }

    private static int CountModifierLines(SerializedProperty choicesProp)
    {
        if (choicesProp == null) return 0;
        int count = 0;
        for (int i = 0; i < choicesProp.arraySize; i++)
        {
            var choice = choicesProp.GetArrayElementAtIndex(i);
            var modsProp = choice.FindPropertyRelative("modifiers");
            if (modsProp != null && modsProp.arraySize > 0) count++;
        }
        return count;
    }

    private static void DrawModifierPreview(Rect area, SerializedProperty choicesProp)
    {
        float lineH = EditorGUIUtility.singleLineHeight;
        float y = area.y;

        for (int i = 0; i < choicesProp.arraySize; i++)
        {
            var choice = choicesProp.GetArrayElementAtIndex(i);
            var modsProp = choice.FindPropertyRelative("modifiers");
            if (modsProp == null || modsProp.arraySize == 0) continue;

            DrawChoiceModifierLine(new Rect(area.x, y, area.width, lineH), i, modsProp);
            y += lineH;
        }
    }

    private static void DrawChoiceModifierLine(Rect rect, int choiceIndex, SerializedProperty modsProp)
    {
        string indexStr = $"[{choiceIndex}] ";
        float indexW = EditorStyles.miniBoldLabel.CalcSize(new GUIContent(indexStr)).x;
        EditorGUI.LabelField(
            new Rect(rect.x, rect.y, indexW, rect.height),
            indexStr,
            EditorStyles.miniBoldLabel);

        float x = rect.x + indexW;
        float rightLimit = rect.xMax;

        for (int j = 0; j < modsProp.arraySize; j++)
        {
            var mod = modsProp.GetArrayElementAtIndex(j);
            var varRef = mod.FindPropertyRelative("variable")?.objectReferenceValue as DialogueVariable;
            if (varRef == null) continue;

            var op = (VariableOperation)mod.FindPropertyRelative("operation").enumValueIndex;
            int amount = mod.FindPropertyRelative("amount").intValue;
            string text = $"  {varRef.displayName} {DialogueDrawerUtility.GetOperationSymbol(op)}{amount}";
            float w = EditorStyles.miniLabel.CalcSize(new GUIContent(text)).x;

            if (x + w > rightLimit) break;

            EditorGUI.LabelField(
                new Rect(x, rect.y, w, rect.height),
                text,
                DialogueDrawerUtility.GetOperationLabelStyle(op));
            x += w;
        }
    }

    // ------------------------------------------------------------------
    //  COMPACT
    // ------------------------------------------------------------------
    private void DrawCompact(Rect pos, SerializedProperty property)
    {
        float y = pos.y;
        var it = property.Copy();
        var end = it.GetEndProperty();
        bool enterChildren = true;
        while (it.NextVisible(enterChildren) && !SerializedProperty.EqualContents(it, end))
        {
            float h = EditorGUI.GetPropertyHeight(it, true);
            EditorGUI.PropertyField(new Rect(pos.x, y, pos.width, h), it, true);
            y += h + Gap;
            enterChildren = false;
        }
    }

    // ------------------------------------------------------------------
    //  ERROR / HELPERS
    // ------------------------------------------------------------------
    private static void DrawMissingType(Rect pos)
    {
        EditorGUI.DrawRect(pos, DialogueDrawerUtility.ErrorBg);
        Rect inner = new(pos.x + 4f, pos.y + 2f, pos.width - 8f, pos.height - 4f);
        EditorGUI.HelpBox(inner,
            "Tipo no asignado. Elimina este nodo y agrégalo de nuevo con los botones de arriba.",
            MessageType.Error);
    }

    private static void DrawTypeLabel(Rect portraitRect, string typeName)
    {
        Rect labelRect = new(
            portraitRect.x,
            portraitRect.yMax - TypeLabelH,
            portraitRect.width,
            TypeLabelH);
        EditorGUI.DrawRect(labelRect, DialogueDrawerUtility.TypeLabelBg);
        GUI.Label(labelRect, typeName, DialogueDrawerUtility.CenteredMiniBold);
    }

    private static int CountLines(string s)
    {
        if (string.IsNullOrEmpty(s)) return 1;
        int count = 1;
        for (int i = 0; i < s.Length; i++)
            if (s[i] == '\n') count++;
        return count;
    }

    private static int CountWords(string s)
    {
        if (string.IsNullOrEmpty(s)) return 0;
        int count = 0;
        bool inWord = false;
        for (int i = 0; i < s.Length; i++)
        {
            if (char.IsWhiteSpace(s[i]))
            {
                inWord = false;
            }
            else if (!inWord)
            {
                count++;
                inWord = true;
            }
        }
        return count;
    }
}
