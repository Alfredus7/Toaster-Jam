using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DialogueCharacter))]
public class DialogueCharacterEditorDrawer : Editor
{
    private const float PortraitSize = 180f;
    private const float ExpressionThumb = 72f;
    private const float CardPadding = 6f;

    private SerializedProperty nameProp;
    private SerializedProperty portraitProp;
    private SerializedProperty materialProp;
    private SerializedProperty expressionsProp;

    // Estilos cacheados (evita crear GUIStyle en cada repaint).
    private GUIStyle titleStyle;
    private GUIStyle countStyle;
    private GUIStyle sectionStyle;
    private GUIStyle emptyPortraitStyle;
    private GUIStyle emptyThumbStyle;

    // Material temporal para preview (evita ensuciar el asset compartido)
    private Material tempPreviewMat;

    private void OnEnable()
    {
        nameProp = serializedObject.FindProperty("characterName");
        portraitProp = serializedObject.FindProperty("portrait");
        materialProp = serializedObject.FindProperty("Material");
        expressionsProp = serializedObject.FindProperty("expressions");
    }

    private void OnDisable()
    {
        if (tempPreviewMat != null)
        {
            Object.DestroyImmediate(tempPreviewMat);
            tempPreviewMat = null;
        }
    }

    private void EnsureStyles()
    {
        if (titleStyle != null) return;

        titleStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 16,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(12, 0, 0, 0),
            clipping = TextClipping.Clip
        };
        titleStyle.normal.textColor = new Color(0.94f, 0.94f, 0.96f);

        countStyle = new GUIStyle(EditorStyles.miniBoldLabel)
        {
            alignment = TextAnchor.MiddleRight,
            padding = new RectOffset(0, 12, 0, 0)
        };
        countStyle.normal.textColor = new Color(0.65f, 0.65f, 0.70f);

        sectionStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 12,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(10, 0, 0, 0)
        };
        sectionStyle.normal.textColor = new Color(0.88f, 0.88f, 0.90f);

        emptyPortraitStyle = new GUIStyle(EditorStyles.centeredGreyMiniLabel)
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };

        emptyThumbStyle = new GUIStyle(EditorStyles.centeredGreyMiniLabel)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 9
        };
    }

    // ================================================================
    //  ROOT
    // ================================================================
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EnsureStyles();

        DrawBanner();
        EditorGUILayout.Space(10);

        DrawCharacterSection();
        EditorGUILayout.Space(14);

        DrawExpressionsSection();

        serializedObject.ApplyModifiedProperties();
    }

    // ================================================================
    //  BANNER
    // ================================================================
    private void DrawBanner()
    {
        var character = (DialogueCharacter)target;
        string title = string.IsNullOrEmpty(character.characterName)
                        ? "New Character"
                        : character.characterName;

        int count = expressionsProp != null && expressionsProp.isArray
                    ? expressionsProp.arraySize : 0;

        Rect rect = GUILayoutUtility.GetRect(0, 40, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(rect, new Color(0.15f, 0.15f, 0.18f));
        EditorGUI.DrawRect(new Rect(rect.x, rect.y, 4, rect.height),
                           new Color(0.35f, 0.75f, 1f));

        EditorGUI.LabelField(
            new Rect(rect.x, rect.y, rect.width, rect.height),
            title,
            titleStyle);
        EditorGUI.LabelField(
            new Rect(rect.x, rect.y, rect.width, rect.height),
            $"{count} expression{(count == 1 ? "" : "s")}",
            countStyle);
    }

    // ================================================================
    //  CHARACTER
    // ================================================================
    private void DrawCharacterSection()
    {
        DrawSectionHeader("Character");

        EditorGUILayout.BeginHorizontal();

        // --- Preview grande a la izquierda ---
        Rect portraitArea = GUILayoutUtility.GetRect(
            PortraitSize, PortraitSize,
            GUILayout.Width(PortraitSize),
            GUILayout.Height(PortraitSize));

        DrawBigPortrait(
            portraitArea,
            portraitProp.objectReferenceValue as Sprite,
            materialProp.objectReferenceValue as Material);

        GUILayout.Space(12);

        // --- Campos a la derecha ---
        EditorGUILayout.BeginVertical();
        EditorGUILayout.Space(2);
        EditorGUILayout.PropertyField(nameProp, new GUIContent("Name"));
        EditorGUILayout.Space(2);
        EditorGUILayout.PropertyField(portraitProp, new GUIContent("Portrait"));
        EditorGUILayout.Space(2);
        EditorGUILayout.PropertyField(materialProp, new GUIContent("Material"));
        EditorGUILayout.EndVertical();

        EditorGUILayout.EndHorizontal();
    }

    // ================================================================
    //  EXPRESSIONS
    // ================================================================
    private void DrawExpressionsSection()
    {
        DrawSectionHeader("Expressions");

        if (expressionsProp == null)
            return;

        if (expressionsProp.arraySize == 0)
        {
            EditorGUILayout.HelpBox(
                "No hay expresiones alternativas.\nLas líneas con una expresión específica usarán el Portrait por defecto.",
                MessageType.Info);
        }

        int removeIndex = -1;

        for (int i = 0; i < expressionsProp.arraySize; i++)
        {
            var element = expressionsProp.GetArrayElementAtIndex(i);
            if (DrawExpressionCard(element))
                removeIndex = i;
        }

        if (removeIndex >= 0 && removeIndex < expressionsProp.arraySize)
        {
            // Es una lista de clases serializables (no UnityEngine.Object):
            // DeleteArrayElementAtIndex elimina el elemento en una sola llamada.
            expressionsProp.DeleteArrayElementAtIndex(removeIndex);
        }

        EditorGUILayout.Space(4);

        if (GUILayout.Button(new GUIContent("+  Add Expression", "Add a new expression card"), GUILayout.Height(26)))
            AddExpressionSmart();
    }

    /// <summary>Dibuja una card. Devuelve true si se pidió borrar.</summary>
    private bool DrawExpressionCard(SerializedProperty element)
    {
        var exprProp = element.FindPropertyRelative("expression");
        var spriteProp = element.FindPropertyRelative("sprite");

        var expression = (DialogueExpression)exprProp.enumValueIndex;
        Color accent = DialogueExpressionHelper.GetColor(expression);

        float cardHeight = ExpressionThumb + CardPadding * 2;
        Rect cardRect = GUILayoutUtility.GetRect(0, cardHeight, GUILayout.ExpandWidth(true));
        cardRect.y += 2;
        cardRect.height -= 2;

        // Fondo + franja de acento
        EditorGUI.DrawRect(cardRect, new Color(0.20f, 0.20f, 0.22f));
        EditorGUI.DrawRect(new Rect(cardRect.x, cardRect.y, 3, cardRect.height), accent);

        // --- Thumbnail ---
        Rect thumbRect = new Rect(
            cardRect.x + CardPadding + 4,
            cardRect.y + CardPadding,
            ExpressionThumb,
            ExpressionThumb);

        DrawThumbnail(thumbRect, spriteProp.objectReferenceValue as Sprite, accent);

        // --- Campos ---
        float fieldsX = thumbRect.xMax + 10;
        float fieldsW = Mathf.Max(0f, cardRect.xMax - fieldsX - 40);

        Rect lbl1 = new Rect(fieldsX, cardRect.y + CardPadding, fieldsW, 14);
        GUI.Label(lbl1, "Expression", EditorStyles.miniLabel);

        Rect fld1 = new Rect(fieldsX, lbl1.yMax + 1, fieldsW, EditorGUIUtility.singleLineHeight);
        if (GUI.Button(fld1, new GUIContent(expression.ToString(), "Change expression"), EditorStyles.popup))
            ShowExpressionMenu(exprProp);

        Rect lbl2 = new Rect(fieldsX, fld1.yMax + 6, fieldsW, 14);
        GUI.Label(lbl2, "Sprite", EditorStyles.miniLabel);

        Rect fld2 = new Rect(fieldsX, lbl2.yMax + 1, fieldsW, EditorGUIUtility.singleLineHeight);
        EditorGUI.PropertyField(fld2, spriteProp, GUIContent.none);

        // --- Botón delete ---
        Rect delRect = new Rect(cardRect.xMax - 30, cardRect.y + CardPadding, 22, 22);
        Color oldBg = GUI.backgroundColor;
        GUI.backgroundColor = new Color(1f, 0.72f, 0.72f, 1f);
        bool delete = GUI.Button(delRect, new GUIContent("✕", "Delete expression"));
        GUI.backgroundColor = oldBg;
        if (delete) return true;

        return false;
    }

    /// <summary>Menú desplegable de expresiones.</summary>
    private void ShowExpressionMenu(SerializedProperty exprProp)
    {
        var menu = new GenericMenu();
        var current = (DialogueExpression)exprProp.enumValueIndex;

        foreach (DialogueExpression e in System.Enum.GetValues(typeof(DialogueExpression)))
        {
            var captured = e;
            menu.AddItem(
                new GUIContent(e.ToString()),
                captured == current,
                () =>
                {
                    exprProp.enumValueIndex = (int)captured;
                    exprProp.serializedObject.ApplyModifiedProperties();
                });
        }

        menu.ShowAsContext();
    }

    /// <summary>Añade una nueva expresión eligiendo la primera que no esté en uso.</summary>
    private void AddExpressionSmart()
    {
        int idx = expressionsProp.arraySize;
        expressionsProp.InsertArrayElementAtIndex(idx);
        var newElem = expressionsProp.GetArrayElementAtIndex(idx);

        var used = new HashSet<DialogueExpression>();
        for (int i = 0; i < idx; i++)
        {
            used.Add((DialogueExpression)expressionsProp
                .GetArrayElementAtIndex(i)
                .FindPropertyRelative("expression")
                .enumValueIndex);
        }

        var next = DialogueExpression.Neutral;
        foreach (DialogueExpression e in System.Enum.GetValues(typeof(DialogueExpression)))
        {
            if (!used.Contains(e)) { next = e; break; }
        }

        newElem.FindPropertyRelative("expression").enumValueIndex = (int)next;
        newElem.FindPropertyRelative("sprite").objectReferenceValue = null;
    }

    // ================================================================
    //  DRAW HELPERS
    // ================================================================
    private void DrawSectionHeader(string title)
    {
        Rect rect = GUILayoutUtility.GetRect(0, 24, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(rect, new Color(0.16f, 0.16f, 0.18f));
        EditorGUI.DrawRect(new Rect(rect.x, rect.y, 3, rect.height),
                           new Color(0.35f, 0.75f, 1f));

        EditorGUI.LabelField(rect, title, sectionStyle);

        EditorGUILayout.Space(4);
    }

    private void DrawBigPortrait(Rect rect, Sprite sprite, Material mat)
    {
        EditorGUI.DrawRect(rect, new Color(0.14f, 0.14f, 0.16f));
        Rect inner = new Rect(rect.x + 3, rect.y + 3, rect.width - 6, rect.height - 6);
        EditorGUI.DrawRect(inner, new Color(0.20f, 0.20f, 0.22f));
        Rect image = new Rect(inner.x + 4, inner.y + 4, inner.width - 8, inner.height - 8);
        EditorGUI.DrawRect(image, new Color(0.11f, 0.11f, 0.13f));

        if (sprite == null)
        {
            GUI.Label(image, "No portrait", emptyPortraitStyle);
            return;
        }

        DrawSpritePreview(image, sprite, mat);
    }

    private void DrawThumbnail(Rect rect, Sprite sprite, Color accent)
    {
        EditorGUI.DrawRect(rect, accent);
        Rect inner = new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4);
        EditorGUI.DrawRect(inner, new Color(0.13f, 0.13f, 0.15f));

        if (sprite == null)
        {
            GUI.Label(inner, "empty", emptyThumbStyle);
            return;
        }

        DialogueDrawerUtility.DrawSprite(inner, sprite, Color.white);
    }

    private void DrawSpritePreview(Rect rect, Sprite sprite, Material mat)
    {
        if (sprite == null || Event.current.type != EventType.Repaint)
            return;

        if (!DialogueDrawerUtility.TryGetSpriteTexture(sprite, out var tex, out var uv))
            return;

        if (mat == null)
        {
            GUI.DrawTextureWithTexCoords(rect, tex, uv);
            return;
        }

        // Detecta el nombre de la textura principal (Built-in y URP)
        string mainTexProp = mat.HasProperty("_MainTex") ? "_MainTex"
                           : mat.HasProperty("_BaseMap") ? "_BaseMap"
                           : null;

        if (mainTexProp == null)
        {
            GUI.DrawTextureWithTexCoords(rect, tex, uv);
            return;
        }

        // Material temporal para no marcar el asset como dirty
        if (tempPreviewMat == null || tempPreviewMat.shader != mat.shader)
        {
            if (tempPreviewMat != null)
                Object.DestroyImmediate(tempPreviewMat);

            tempPreviewMat = new Material(mat.shader)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        tempPreviewMat.CopyPropertiesFromMaterial(mat);
        tempPreviewMat.SetTexture(mainTexProp, tex);

        Graphics.DrawTexture(rect, tex, uv, 0, 0, 0, 0, tempPreviewMat);
    }
}
