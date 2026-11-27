using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(DialogueType), true)]
public class DialogueTypeDrawer : PropertyDrawer
{
    private const float PortraitSize = 64f;
    private const float Padding = 6f;
    private const float MinTextHeight = 42f;
    private const float Gap = 2f;
    private const float TypeBarWidth = 3f;
    private const float TypeLabelH = 14f;
    private const float MiniPortraitSize = 32f;
    private const float MiniGap = 4f;

    private static readonly Color BgColor = new(0.13f, 0.13f, 0.13f, 1f);
    private static readonly Color PortraitBg = new(0.25f, 0.25f, 0.25f, 1f);
    private static readonly Color TypeLabelBg = new(0f, 0f, 0f, 0.65f);
    private static readonly Color LineBarColor = new(0.40f, 0.40f, 0.40f, 1f);
    private static readonly Color ChoiceDialogBar = new(0.30f, 0.55f, 0.90f, 1f);
    private static readonly Color ChoiceRouteBar = new(0.95f, 0.65f, 0.20f, 1f);
    // >>> EVENT
    private static readonly Color EventDialogBar = new(0.20f, 0.85f, 0.85f, 1f);
    private static readonly Color ErrorBg = new(0.50f, 0.15f, 0.15f, 1f);

    private static readonly Color SpeakerOutlineColor = new(1f, 0.85f, 0.20f, 1f);
    private static readonly Color NonSpeakerTint = new(0.45f, 0.45f, 0.45f, 1f);

    private static readonly Color ModAddColor = new(0.55f, 0.90f, 0.55f, 1f);
    private static readonly Color ModSubColor = new(0.95f, 0.55f, 0.55f, 1f);
    private static readonly Color ModSetColor = new(0.55f, 0.75f, 0.95f, 1f);

    // >>> EVENT
    private const float ChangeBtnWidth = 90f;
    private const float EmptyEventHelpHeight = 44f;

    // ------------------------------------------------------------------
    //  HEIGHT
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
            EventDialog => GetEventDialogHeight(property), // >>> EVENT
            _ => EditorGUIUtility.singleLineHeight
        };
    }

    private float GetLineHeight(SerializedProperty property)
    {
        var textProp = property.FindPropertyRelative("text");
        var charsProp = property.FindPropertyRelative("characters");

        string text = textProp?.stringValue ?? "";
        float textH = Mathf.Max(
            EditorGUIUtility.singleLineHeight * CountLines(text) + Padding * 2,
            MinTextHeight);

        float charsH = charsProp != null
            ? EditorGUI.GetPropertyHeight(charsProp, true)
            : 0f;

        return Padding
             + PortraitSize
             + Gap
             + MiniPortraitSize
             + Gap
             + textH
             + (charsProp != null ? Gap + charsH : 0f)
             + Padding;
    }

    private float GetChoiceBlockHeight(SerializedProperty property)
    {
        var choicesProp = property.FindPropertyRelative("choices");

        float choicesH = choicesProp != null
            ? ChoiceListDrawer.GetHeight(choicesProp)
            : EditorGUIUtility.singleLineHeight;

        float previewH = GetModifierPreviewHeight(choicesProp);
        return Padding * 2 + choicesH + previewH;
    }

    // >>> EVENT
    private float GetEventDialogHeight(SerializedProperty property)
    {
        var evtProp = property.FindPropertyRelative("dialogueEvent");
        float lineH = EditorGUIUtility.singleLineHeight;

        float contentH;
        if (evtProp == null || evtProp.managedReferenceValue == null)
            contentH = EmptyEventHelpHeight;
        else
            contentH = GetManagedRefFieldsHeight(evtProp);

        return Padding * 2 + lineH + Gap + contentH;
    }

    // >>> EVENT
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
        EditorGUI.DrawRect(pos, BgColor);

        switch (node)
        {
            case ChoiceDialog: DrawChoiceBlock(pos, property, false); break;
            case ChoiceRoute: DrawChoiceBlock(pos, property, true); break;
            case DialogueLine line: DrawDialogueLineBlock(pos, property, line); break;
            case EventDialog: DrawEventDialogBlock(pos, property); break; // >>> EVENT
        }

        EditorGUI.EndProperty();
    }

    // ------------------------------------------------------------------
    //  EVENT DIALOG  // >>> EVENT
    // ------------------------------------------------------------------
    private void DrawEventDialogBlock(Rect pos, SerializedProperty property)
    {
        EditorGUI.DrawRect(new Rect(pos.x, pos.y, TypeBarWidth, pos.height), EventDialogBar);

        pos.x += TypeBarWidth + Padding;
        pos.width -= TypeBarWidth + Padding * 2;
        pos.y += Padding;
        pos.height -= Padding * 2;

        var evtProp = property.FindPropertyRelative("dialogueEvent");
        float lineH = EditorGUIUtility.singleLineHeight;

        // Header: "Event: <Tipo>" + [Change...]
        Rect headerRect = new(pos.x, pos.y, pos.width, lineH);
        string typeName = evtProp?.managedReferenceValue?.GetType().Name ?? "(sin evento)";

        EditorGUI.LabelField(
            new Rect(headerRect.x, headerRect.y,
                     headerRect.width - ChangeBtnWidth - Gap, headerRect.height),
            $"Event: {typeName}",
            EditorStyles.boldLabel);

        if (GUI.Button(
            new Rect(headerRect.xMax - ChangeBtnWidth, headerRect.y,
                     ChangeBtnWidth, headerRect.height),
            "Change..."))
        {
            ShowEventTypeMenu(evtProp);
        }

        // Contenido
        float contentY = headerRect.yMax + Gap;
        float contentH = pos.yMax - contentY;
        if (contentH <= 0f) return;

        Rect contentRect = new(pos.x, contentY, pos.width, contentH);

        if (evtProp == null || evtProp.managedReferenceValue == null)
        {
            EditorGUI.HelpBox(contentRect,
                "Sin evento asignado. Usa 'Change...' para elegir uno.",
                MessageType.Warning);
            return;
        }

        DrawManagedRefFields(contentRect, evtProp);
    }

    // >>> EVENT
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
            if (y + h > rect.yMax) break;
            EditorGUI.PropertyField(new Rect(rect.x, y, rect.width, h), it, true);
            y += h + Gap;
            enterChildren = false;
        }
    }

    // >>> EVENT (sin botón Clear)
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
    //  DialogueLine
    // ------------------------------------------------------------------
    private void DrawDialogueLineBlock(Rect pos, SerializedProperty property, DialogueLine node)
    {
        EditorGUI.DrawRect(new Rect(pos.x, pos.y, TypeBarWidth, pos.height), LineBarColor);

        pos.x += TypeBarWidth + Padding;
        pos.width -= TypeBarWidth + Padding * 2;
        pos.y += Padding;
        pos.height -= Padding * 2;

        var charsProp = property.FindPropertyRelative("characters");
        var speakerProp = property.FindPropertyRelative("speakerIndex");
        var textProp = property.FindPropertyRelative("text");

        if (charsProp != null)
            SerializedReferenceCloner.FixDuplicateReferences(charsProp);

        int speakerIdx = speakerProp?.intValue ?? 0;
        int charsCount = charsProp?.arraySize ?? 0;

        int displayIdx = speakerIdx;
        if (charsCount == 0) displayIdx = -1;
        else if (displayIdx >= charsCount) displayIdx = charsCount - 1;

        CharacterInDialogue speaker = null;
        SerializedProperty speakerEl = null;
        if (displayIdx >= 0 && charsProp != null && displayIdx < charsProp.arraySize)
        {
            speakerEl = charsProp.GetArrayElementAtIndex(displayIdx);
            if (node?.characters != null && displayIdx < node.characters.Length)
                speaker = node.characters[displayIdx];
        }

        var character = speaker?.character;
        var expression = speaker?.expression ?? DialogueExpression.Neutral;
        var exprProp = speakerEl?.FindPropertyRelative("expression");

        float lineH = EditorGUIUtility.singleLineHeight;

        Rect portraitRect = new(pos.x, pos.y, PortraitSize, PortraitSize);
        DrawSprite(portraitRect, character != null ? character.GetPortrait(expression) : null);
        DrawTypeLabel(portraitRect, "Line");

        float rightX = pos.x + PortraitSize + Padding;
        float rightW = pos.width - PortraitSize - Padding;

        Rect nameRect = new(rightX, pos.y + 2, rightW, lineH);
        EditorGUI.LabelField(nameRect,
            character != null ? character.characterName : "Sin personaje",
            EditorStyles.boldLabel);

        Rect exprRect = new(rightX, nameRect.yMax + Gap, rightW, lineH);
        if (exprProp != null && character != null)
            DrawExpressionPopup(exprRect, exprProp, character);
        else
            EditorGUI.LabelField(exprRect, "(agrega un personaje abajo)", EditorStyles.miniLabel);

        float thumbsY = pos.y + PortraitSize + Gap;
        Rect thumbsRect = new(pos.x, thumbsY, pos.width, MiniPortraitSize);
        DrawSpeakerThumbnails(thumbsRect, charsProp, speakerProp);

        float textY = thumbsY + MiniPortraitSize + Gap;
        float textH = Mathf.Max(
            lineH * CountLines(textProp?.stringValue ?? "") + Padding * 2,
            MinTextHeight);
        EditorGUI.PropertyField(
            new Rect(pos.x, textY, pos.width, textH),
            textProp, new GUIContent(" "));

        if (charsProp != null)
        {
            float arrY = textY + textH + Gap;
            float arrH = pos.yMax - arrY;
            if (arrH > 0f)
                EditorGUI.PropertyField(
                    new Rect(pos.x, arrY, pos.width, arrH),
                    charsProp,
                    new GUIContent("Characters"),
                    true);
        }
    }

    // ------------------------------------------------------------------
    //  Miniaturas
    // ------------------------------------------------------------------
    private static void DrawSpeakerThumbnails(
        Rect rowRect, SerializedProperty charsProp, SerializedProperty speakerProp)
    {
        int n = charsProp?.arraySize ?? 0;
        int speakerIdx = speakerProp != null ? speakerProp.intValue : -1;

        float x = rowRect.x;

        Rect noneRect = new(x, rowRect.y, MiniPortraitSize, MiniPortraitSize);
        if (GUI.Button(noneRect, new GUIContent("", "Ninguno"), GUIStyle.none))
        {
            if (speakerProp != null) speakerProp.intValue = -1;
            GUI.changed = true;
        }
        EditorGUI.DrawRect(noneRect, new Color(0.13f, 0.13f, 0.13f, 1f));
        GUI.Label(noneRect, "NONE", EditorStyles.centeredGreyMiniLabel);
        if (speakerIdx == -1) DrawOutline(noneRect, SpeakerOutlineColor, 2f);

        x += MiniPortraitSize + MiniGap;

        for (int i = 0; i < n; i++)
        {
            var el = charsProp.GetArrayElementAtIndex(i);
            var charP = el.FindPropertyRelative("character");
            var exprP = el.FindPropertyRelative("expression");

            var ch = charP?.objectReferenceValue as DialogueCharacter;
            var expr = exprP != null ? (DialogueExpression)exprP.enumValueIndex : DialogueExpression.Neutral;
            var sprite = ch != null ? ch.GetPortrait(expr) : null;
            string name = ch != null ? ch.characterName : "(vacío)";

            Rect r = new(x, rowRect.y, MiniPortraitSize, MiniPortraitSize);
            if (GUI.Button(r, new GUIContent("", $"[{i}] {name}"), GUIStyle.none))
            {
                if (speakerProp != null) speakerProp.intValue = i;
                GUI.changed = true;
            }

            Color tint = (i == speakerIdx) ? Color.white : NonSpeakerTint;
            DrawMiniSprite(r, sprite, tint);
            if (i == speakerIdx) DrawOutline(r, SpeakerOutlineColor, 2f);

            x += MiniPortraitSize + MiniGap;
        }

        float labelX = x + Gap * 2;
        if (labelX < rowRect.xMax)
        {
            string speakerName = "(Ninguno)";
            if (speakerIdx >= 0 && speakerIdx < n)
            {
                var el = charsProp.GetArrayElementAtIndex(speakerIdx);
                var ch = el.FindPropertyRelative("character")?.objectReferenceValue as DialogueCharacter;
                speakerName = ch != null ? ch.characterName : "(vacío)";
            }

            Rect labelRect = new(labelX, rowRect.y, rowRect.xMax - labelX, MiniPortraitSize);
            EditorGUI.LabelField(labelRect, $"Speaker: {speakerName}", EditorStyles.boldLabel);
        }
    }

    private static void DrawMiniSprite(Rect rect, Sprite sprite, Color tint)
    {
        EditorGUI.DrawRect(rect, PortraitBg);
        if (sprite == null) return;
        if (Event.current.type != EventType.Repaint) return;

        Texture2D tex = sprite.texture;
        if (tex == null) return;

        Rect tr = sprite.textureRect;
        Rect uv = new Rect(tr.x / tex.width, tr.y / tex.height,
                           tr.width / tex.width, tr.height / tex.height);

        var old = GUI.color;
        GUI.color = tint;
        GUI.DrawTextureWithTexCoords(rect, tex, uv, true);
        GUI.color = old;
    }

    private static void DrawOutline(Rect r, Color c, float thickness)
    {
        EditorGUI.DrawRect(new Rect(r.x, r.y, r.width, thickness), c);
        EditorGUI.DrawRect(new Rect(r.x, r.yMax - thickness, r.width, thickness), c);
        EditorGUI.DrawRect(new Rect(r.x, r.y, thickness, r.height), c);
        EditorGUI.DrawRect(new Rect(r.xMax - thickness, r.y, thickness, r.height), c);
    }

    // ------------------------------------------------------------------
    //  CHOICE
    // ------------------------------------------------------------------
    private void DrawChoiceBlock(Rect pos, SerializedProperty property, bool isRoute)
    {
        Color barColor = isRoute ? ChoiceRouteBar : ChoiceDialogBar;
        EditorGUI.DrawRect(new Rect(pos.x, pos.y, TypeBarWidth, pos.height), barColor);

        pos.x += TypeBarWidth + Padding;
        pos.width -= TypeBarWidth + Padding * 2;
        pos.y += Padding;
        pos.height -= Padding * 2;

        var choicesProp = property.FindPropertyRelative("choices");
        if (choicesProp == null) return;

        SerializedReferenceCloner.FixDuplicateReferences(choicesProp);

        float choicesH = ChoiceListDrawer.GetHeight(choicesProp);
        ChoiceListDrawer.Draw(
            new Rect(pos.x, pos.y, pos.width, choicesH),
            choicesProp,
            isRoute ? "Routes" : "Choices");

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
        EditorGUI.LabelField(new Rect(rect.x, rect.y, indexW, rect.height),
            indexStr, EditorStyles.miniBoldLabel);

        float x = rect.x + indexW;
        float rightLimit = rect.xMax;

        for (int j = 0; j < modsProp.arraySize; j++)
        {
            var mod = modsProp.GetArrayElementAtIndex(j);
            var varRef = mod.FindPropertyRelative("variable")?.objectReferenceValue as DialogueVariable;
            if (varRef == null) continue;

            var op = (VariableOperation)mod.FindPropertyRelative("operation").enumValueIndex;
            int amount = mod.FindPropertyRelative("amount").intValue;

            string opStr = op switch
            {
                VariableOperation.Add => "+",
                VariableOperation.Subtract => "-",
                VariableOperation.Set => "=",
                _ => "?"
            };
            string text = $"  {varRef.displayName} {opStr}{amount}";
            float w = EditorStyles.miniLabel.CalcSize(new GUIContent(text)).x;

            if (x + w > rightLimit) break;

            var style = new GUIStyle(EditorStyles.miniLabel);
            style.normal.textColor = op switch
            {
                VariableOperation.Add => ModAddColor,
                VariableOperation.Subtract => ModSubColor,
                VariableOperation.Set => ModSetColor,
                _ => Color.white
            };
            EditorGUI.LabelField(new Rect(x, rect.y, w, rect.height), text, style);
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
    //  DROPDOWN FILTRADO
    // ------------------------------------------------------------------
    internal static void DrawExpressionPopup(
        Rect rect, SerializedProperty exprProp, DialogueCharacter character)
    {
        var current = (DialogueExpression)exprProp.enumValueIndex;

        var available = new List<DialogueExpression> { DialogueExpression.Neutral };
        if (character != null && character.expressions != null)
        {
            foreach (var e in character.expressions)
            {
                if (e == null || e.sprite == null) continue;
                if (available.Contains(e.expression)) continue;
                available.Add(e.expression);
            }
        }

        string display = current.ToString();
        if (!available.Contains(current))
            display += "  (no asignada)";

        if (!GUI.Button(rect, display, EditorStyles.popup)) return;

        var menu = new GenericMenu();
        foreach (var expr in available)
        {
            var captured = expr;
            menu.AddItem(new GUIContent(expr.ToString()), captured == current, () =>
            {
                exprProp.enumValueIndex = (int)captured;
                exprProp.serializedObject.ApplyModifiedProperties();
            });
        }
        menu.ShowAsContext();
    }

    // ------------------------------------------------------------------
    //  ERROR / helpers
    // ------------------------------------------------------------------
    private static void DrawMissingType(Rect pos)
    {
        EditorGUI.DrawRect(pos, ErrorBg);
        Rect inner = new(pos.x + 4, pos.y + 2, pos.width - 8, pos.height - 4);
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
        EditorGUI.DrawRect(labelRect, TypeLabelBg);
        GUI.Label(labelRect, typeName, EditorStyles.miniLabel);
    }

    private void DrawSprite(Rect rect, Sprite sprite)
    {
        EditorGUI.DrawRect(rect, PortraitBg);
        if (sprite == null)
        {
            EditorGUI.HelpBox(rect, "No\nPortrait", MessageType.None);
            return;
        }
        if (Event.current.type != EventType.Repaint) return;

        Texture2D tex = sprite.texture;
        if (tex == null) return;

        Rect tr = sprite.textureRect;
        Rect uv = new Rect(tr.x / tex.width, tr.y / tex.height,
                           tr.width / tex.width, tr.height / tex.height);
        GUI.DrawTextureWithTexCoords(rect, tex, uv);
    }

    private static int CountLines(string s)
    {
        if (string.IsNullOrEmpty(s)) return 1;
        int count = 1;
        for (int i = 0; i < s.Length; i++)
            if (s[i] == '\n') count++;
        return count;
    }
}