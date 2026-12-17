using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Estilos, colores y helpers compartidos por los drawers del sistema de diálogo.
/// </summary>
internal static class DialogueDrawerUtility
{
    public const float Gap = 4f;
    public const float SmallGap = 2f;
    public const float Pad = 6f;
    public const float MiniButtonWidth = 22f;
    public const float MiniButtonGap = 3f;
    public const float HintHeight = 22f;

    // Alto de la cabecera de InlineChoice / RouteChoice (también usado
    // por ChoiceListDrawer para colocar el handle de arrastre).
    public const float ChoiceHeaderHeight = 24f;

    // ------------------------------------------------------------------
    //  COLORES
    // ------------------------------------------------------------------
    public static readonly Color PanelBg = new(0.13f, 0.13f, 0.14f, 1f);
    public static readonly Color CardBg = new(0.15f, 0.15f, 0.16f, 1f);
    public static readonly Color CardHeaderBg = new(0.19f, 0.19f, 0.21f, 1f);
    public static readonly Color NodeHeaderBg = new(0.17f, 0.17f, 0.19f, 1f);
    public static readonly Color NodeHeaderSelectedBg = new(0.23f, 0.23f, 0.26f, 1f);
    public static readonly Color ItemHeaderBg = new(0.18f, 0.18f, 0.20f, 1f);
    public static readonly Color ItemBg = new(0.16f, 0.16f, 0.17f, 1f);
    public static readonly Color PortraitBg = new(0.25f, 0.25f, 0.27f, 1f);
    public static readonly Color TypeLabelBg = new(0f, 0f, 0f, 0.65f);
    public static readonly Color BorderColor = new(0f, 0f, 0f, 0.35f);
    public static readonly Color Separator = new(0f, 0f, 0f, 0.28f);
    public static readonly Color ErrorBg = new(0.50f, 0.15f, 0.15f, 1f);

    public static readonly Color MutedText = new(0.66f, 0.66f, 0.70f, 1f);
    public static readonly Color BrightText = new(0.92f, 0.93f, 0.96f, 1f);

    public static readonly Color LineAccent = new(0.55f, 0.58f, 0.64f, 1f);
    public static readonly Color ChoiceAccent = new(0.30f, 0.55f, 0.90f, 1f);
    public static readonly Color RouteAccent = new(0.95f, 0.65f, 0.20f, 1f);
    public static readonly Color EventAccent = new(0.20f, 0.85f, 0.85f, 1f);

    public static readonly Color SpeakerOutlineColor = new(1f, 0.85f, 0.20f, 1f);
    public static readonly Color HoverOutlineColor = new(1f, 1f, 1f, 0.35f);
    public static readonly Color NonSpeakerTint = new(0.45f, 0.45f, 0.45f, 1f);

    public static readonly Color ModAddColor = new(0.55f, 0.90f, 0.55f, 1f);
    public static readonly Color ModSubColor = new(0.95f, 0.55f, 0.55f, 1f);
    public static readonly Color ModSetColor = new(0.55f, 0.75f, 0.95f, 1f);

    public static Color ArrayBgColor =>
        EditorGUIUtility.isProSkin
            ? new Color(0.20f, 0.20f, 0.22f, 1f)
            : new Color(0.76f, 0.76f, 0.76f, 1f);

    // ------------------------------------------------------------------
    //  ESTILOS CACHEADOS
    // ------------------------------------------------------------------
    private static GUIStyle _headerTitle;
    private static GUIStyle _sectionTitle;
    private static GUIStyle _subHeader;
    private static GUIStyle _mini;
    private static GUIStyle _miniBold;
    private static GUIStyle _centeredMini;
    private static GUIStyle _centeredMiniBold;
    private static GUIStyle _centeredMutedMini;
    private static GUIStyle _tinyCaption;
    private static GUIStyle _foldoutLabel;

    private static GUIStyle _opAdd;
    private static GUIStyle _opSub;
    private static GUIStyle _opSet;
    private static GUIStyle _opNeutral;

    public static GUIStyle HeaderTitle =>
        _headerTitle ??= MakeLabelStyle(EditorStyles.boldLabel, TextAnchor.MiddleLeft, 12, BrightText);

    public static GUIStyle SectionTitle =>
        _sectionTitle ??= MakeLabelStyle(EditorStyles.boldLabel, TextAnchor.MiddleLeft, 11, BrightText);

    public static GUIStyle SubHeader =>
        _subHeader ??= MakeLabelStyle(EditorStyles.miniBoldLabel, TextAnchor.MiddleLeft, 10, new Color(0.84f, 0.85f, 0.89f, 1f));

    public static GUIStyle Mini =>
        _mini ??= MakeLabelStyle(EditorStyles.miniLabel, TextAnchor.MiddleLeft, 9, MutedText);

    public static GUIStyle MiniBold =>
        _miniBold ??= MakeLabelStyle(EditorStyles.miniBoldLabel, TextAnchor.MiddleLeft, 9, BrightText);

    public static GUIStyle CenteredMini =>
        _centeredMini ??= MakeLabelStyle(EditorStyles.miniLabel, TextAnchor.MiddleCenter, 9, MutedText);

    public static GUIStyle CenteredMiniBold =>
        _centeredMiniBold ??= MakeLabelStyle(EditorStyles.miniBoldLabel, TextAnchor.MiddleCenter, 9, BrightText);

    public static GUIStyle CenteredMutedMini =>
        _centeredMutedMini ??= MakeLabelStyle(EditorStyles.centeredGreyMiniLabel, TextAnchor.MiddleCenter, 9, MutedText);

    public static GUIStyle TinyCaption =>
        _tinyCaption ??= MakeLabelStyle(EditorStyles.miniBoldLabel, TextAnchor.MiddleLeft, 8, new Color(0.60f, 0.62f, 0.68f, 1f));

    public static GUIStyle FoldoutLabel =>
        _foldoutLabel ??= MakeLabelStyle(EditorStyles.boldLabel, TextAnchor.MiddleLeft, 11, BrightText);

    private static GUIStyle MakeLabelStyle(GUIStyle baseStyle, TextAnchor alignment, int fontSize, Color color)
    {
        var style = new GUIStyle(baseStyle)
        {
            alignment = alignment,
            fontSize = fontSize,
            richText = true,
            clipping = TextClipping.Clip
        };
        style.normal.textColor = color;
        return style;
    }

    public static Color GetOperationColor(VariableOperation op) => op switch
    {
        VariableOperation.Add => ModAddColor,
        VariableOperation.Subtract => ModSubColor,
        VariableOperation.Set => ModSetColor,
        _ => Color.gray
    };

    public static string GetOperationSymbol(VariableOperation op) => op switch
    {
        VariableOperation.Add => "+",
        VariableOperation.Subtract => "-",
        VariableOperation.Set => "=",
        _ => "?"
    };

    public static GUIStyle GetOperationLabelStyle(VariableOperation op)
    {
        switch (op)
        {
            case VariableOperation.Add:
                return _opAdd ??= MakeOperationStyle(ModAddColor);
            case VariableOperation.Subtract:
                return _opSub ??= MakeOperationStyle(ModSubColor);
            case VariableOperation.Set:
                return _opSet ??= MakeOperationStyle(ModSetColor);
            default:
                return _opNeutral ??= MakeOperationStyle(Color.white);
        }
    }

    private static GUIStyle MakeOperationStyle(Color color)
    {
        var style = new GUIStyle(EditorStyles.miniLabel)
        {
            alignment = TextAnchor.MiddleLeft,
            clipping = TextClipping.Clip
        };
        style.normal.textColor = color;
        return style;
    }

    // ------------------------------------------------------------------
    //  DIBUJO DE PANELES
    // ------------------------------------------------------------------
    public static void DrawPanel(Rect rect, Color color)
    {
        EditorGUI.DrawRect(rect, color);
    }

    public static void DrawAccent(Rect rect, Color color, float width = 3f)
    {
        EditorGUI.DrawRect(new Rect(rect.x, rect.y, width, rect.height), color);
    }

    public static void DrawBorder(Rect rect, Color color, float thickness = 1f)
    {
        EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
        EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
        EditorGUI.DrawRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
        EditorGUI.DrawRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
    }

    public static void DrawOutline(Rect r, Color c, float thickness)
    {
        EditorGUI.DrawRect(new Rect(r.x, r.y, r.width, thickness), c);
        EditorGUI.DrawRect(new Rect(r.x, r.yMax - thickness, r.width, thickness), c);
        EditorGUI.DrawRect(new Rect(r.x, r.y, thickness, r.height), c);
        EditorGUI.DrawRect(new Rect(r.xMax - thickness, r.y, thickness, r.height), c);
    }

    public static void DrawSeparator(Rect rect)
    {
        EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, 1f), Separator);
    }

    public static void DrawHint(Rect rect, string text)
    {
        EditorGUI.DrawRect(rect, new Color(0f, 0f, 0f, 0.14f));
        EditorGUI.LabelField(rect, text, CenteredMutedMini);
    }

    // ------------------------------------------------------------------
    //  LISTAS: HEADER + / -
    // ------------------------------------------------------------------
    public static void DrawListHeader(Rect rect, string label, int count, out bool addClicked, out bool removeClicked)
    {
        float btnW = MiniButtonWidth;
        float btnH = Mathf.Min(rect.height, 18f);
        float btnY = rect.y + (rect.height - btnH) * 0.5f;
        float rightX = rect.xMax - btnW * 2f - MiniButtonGap;

        EditorGUI.LabelField(
            new Rect(rect.x, rect.y, Mathf.Max(0f, rightX - rect.x - Gap), rect.height),
            $"{label} ({count})",
            SubHeader);

        addClicked = GUI.Button(
            new Rect(rightX, btnY, btnW, btnH),
            new GUIContent("+", "Add"),
            EditorStyles.miniButton);

        removeClicked = false;
        using (new EditorGUI.DisabledScope(count == 0))
        {
            removeClicked = GUI.Button(
                new Rect(rightX + btnW + MiniButtonGap, btnY, btnW, btnH),
                new GUIContent("\u2212", "Remove last"),
                EditorStyles.miniButton);
        }
    }

    public static SerializedProperty AddElement(SerializedProperty arrayProp, Action<SerializedProperty> initialize = null)
    {
        if (arrayProp == null) return null;

        arrayProp.InsertArrayElementAtIndex(arrayProp.arraySize);
        var element = arrayProp.GetArrayElementAtIndex(arrayProp.arraySize - 1);
        initialize?.Invoke(element);
        arrayProp.serializedObject.ApplyModifiedProperties();
        return element;
    }

    public static bool RemoveLastElement(SerializedProperty arrayProp)
    {
        if (arrayProp == null || arrayProp.arraySize == 0) return false;

        arrayProp.DeleteArrayElementAtIndex(arrayProp.arraySize - 1);
        arrayProp.serializedObject.ApplyModifiedProperties();
        return true;
    }

    // ------------------------------------------------------------------
    //  TEXTO
    // ------------------------------------------------------------------
    public static string ToSingleLine(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        return text.Replace("\r", " ").Replace("\n", " ").Trim();
    }

    public static string Truncate(string text, int maxLength)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLength) return text ?? "";
        if (maxLength <= 1) return "…";
        return text.Substring(0, maxLength - 1) + "…";
    }

    public static string GetChoiceHeader(SerializedProperty choiceText, string fallback)
    {
        string text = choiceText != null ? choiceText.stringValue : null;
        text = ToSingleLine(text);
        if (string.IsNullOrWhiteSpace(text)) return fallback;
        return Truncate(text, 46);
    }

    // ------------------------------------------------------------------
    //  SPRITES
    // ------------------------------------------------------------------
    public static bool TryGetSpriteTexture(Sprite sprite, out Texture2D texture, out Rect uv)
    {
        texture = null;
        uv = default;
        if (sprite == null) return false;

        texture = sprite.texture;
        if (texture == null || texture.width <= 0 || texture.height <= 0) return false;

        Rect tr = sprite.textureRect;
        uv = new Rect(
            tr.x / texture.width,
            tr.y / texture.height,
            tr.width / texture.width,
            tr.height / texture.height);
        return true;
    }

    public static void DrawSprite(Rect rect, Sprite sprite, Color tint, bool drawEmptyLabel = false)
    {
        EditorGUI.DrawRect(rect, PortraitBg);

        if (sprite == null)
        {
            if (drawEmptyLabel) GUI.Label(rect, "No portrait", CenteredMutedMini);
            return;
        }

        if (Event.current.type != EventType.Repaint) return;
        if (!TryGetSpriteTexture(sprite, out var texture, out var uv)) return;

        Color old = GUI.color;
        GUI.color = tint;
        GUI.DrawTextureWithTexCoords(rect, texture, uv, true);
        GUI.color = old;
    }

    // ------------------------------------------------------------------
    //  EXPRESIONES
    // ------------------------------------------------------------------
    public static void DrawExpressionPopup(Rect rect, SerializedProperty exprProp, DialogueCharacter character)
    {
        if (exprProp == null) return;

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
            display += "  (not assigned)";

        Rect barRect = new(rect.x, rect.y + 2f, 3f, Mathf.Max(0f, rect.height - 4f));
        Rect buttonRect = new(rect.x + 4f, rect.y, Mathf.Max(0f, rect.width - 4f), rect.height);
        EditorGUI.DrawRect(barRect, DialogueExpressionHelper.GetColor(current));

        if (!GUI.Button(buttonRect, display, EditorStyles.popup)) return;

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
}
