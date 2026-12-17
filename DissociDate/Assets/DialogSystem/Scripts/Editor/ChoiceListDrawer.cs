using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// ------------------------------------------------------------------
//  Helper compartido: dibuja un array InlineChoice[] / RouteChoice[]
//  con header + botones +/-, fondo tipo array de Unity, estado vacío
//  y arrastre para reordenar las opciones.
// ------------------------------------------------------------------
internal static class ChoiceListDrawer
{
    private const float Gap = 4f;
    private const float ItemGap = 4f;
    private const float InnerPad = 4f;
    private const float EmptyHintHeight = 22f;
    private const float DragHandleWidth = 16f;
    private const float DragHandleHeight = 18f;

    // Estado de arrastre compartido entre frames.
    private static bool dragging;
    private static int dragSource = -1;
    private static int dragTarget = -1;
    private static string dragPath;
    private static UnityEngine.Object dragOwner;

    // ------------------------------------------------------------------
    //  ALTURA
    // ------------------------------------------------------------------
    public static float GetHeight(SerializedProperty choicesProp)
    {
        if (choicesProp == null) return 0f;

        float contentH = 0f;
        if (choicesProp.arraySize == 0)
        {
            contentH = EmptyHintHeight;
        }
        else
        {
            for (int i = 0; i < choicesProp.arraySize; i++)
            {
                var el = choicesProp.GetArrayElementAtIndex(i);
                contentH += EditorGUI.GetPropertyHeight(el, true) + ItemGap;
            }
        }

        return InnerPad * 2f
             + EditorGUIUtility.singleLineHeight
             + Gap
             + contentH;
    }

    // ------------------------------------------------------------------
    //  DIBUJO
    // ------------------------------------------------------------------
    public static void Draw(Rect pos, SerializedProperty choicesProp, string label, bool isRoute)
    {
        if (choicesProp == null) return;

        Color accent = isRoute
            ? DialogueDrawerUtility.RouteAccent
            : DialogueDrawerUtility.ChoiceAccent;

        float fullH = GetHeight(choicesProp);
        EditorGUI.DrawRect(new Rect(pos.x, pos.y, pos.width, fullH), DialogueDrawerUtility.ArrayBgColor);
        DialogueDrawerUtility.DrawBorder(
            new Rect(pos.x, pos.y, pos.width, fullH),
            DialogueDrawerUtility.BorderColor);

        float contentX = pos.x + InnerPad;
        float contentW = Mathf.Max(0f, pos.width - InnerPad * 2f);
        float y = pos.y + InnerPad;

        // ---- Header ----
        Rect headerRect = new(contentX, y, contentW, EditorGUIUtility.singleLineHeight);
        DialogueDrawerUtility.DrawListHeader(
            headerRect,
            label,
            choicesProp.arraySize,
            out bool addClicked,
            out bool removeClicked);

        if (addClicked)
        {
            AddChoice(choicesProp, isRoute);
            return;
        }
        if (removeClicked)
        {
            DialogueDrawerUtility.RemoveLastElement(choicesProp);
            return;
        }

        y += EditorGUIUtility.singleLineHeight + Gap;

        // ---- Estado vacío ----
        if (choicesProp.arraySize == 0)
        {
            DialogueDrawerUtility.DrawHint(
                new Rect(contentX, y, contentW, EmptyHintHeight),
                $"No {(isRoute ? "routes" : "choices")} yet. Press + to create one.");
            return;
        }

        // ---- Elementos ----
        var rowRects = new List<Rect>(choicesProp.arraySize);
        var handleRects = new List<Rect>(choicesProp.arraySize);

        for (int i = 0; i < choicesProp.arraySize; i++)
        {
            var el = choicesProp.GetArrayElementAtIndex(i);
            float h = EditorGUI.GetPropertyHeight(el, true);

            Rect rowRect = new(contentX, y, contentW, h);
            EditorGUI.PropertyField(rowRect, el, GUIContent.none, true);

            Rect handleRect = new(
                rowRect.x + 6f,
                rowRect.y + (DialogueDrawerUtility.ChoiceHeaderHeight - DragHandleHeight) * 0.5f,
                DragHandleWidth,
                DragHandleHeight);

            rowRects.Add(rowRect);
            handleRects.Add(handleRect);

            bool highlighted = dragging && IsSameArray(choicesProp) && dragSource == i;
            DrawDragHandle(handleRect, highlighted, accent);

            y += h + ItemGap;
        }

        ProcessDrag(choicesProp, rowRects, handleRects, accent);
    }

    // ------------------------------------------------------------------
    //  ARRASTRE
    // ------------------------------------------------------------------
    private static void ProcessDrag(
        SerializedProperty choicesProp,
        List<Rect> rowRects,
        List<Rect> handleRects,
        Color accent)
    {
        Event evt = Event.current;

        if (dragging && !IsSameArray(choicesProp))
        {
            // Si se soltó en otra lista/inspector, cancelamos.
            if (evt.type == EventType.MouseUp ||
                evt.type == EventType.Ignore ||
                evt.type == EventType.MouseDown)
            {
                ResetDrag();
            }
            else
            {
                return;
            }
        }

        if (dragging && IsSameArray(choicesProp))
        {
            if (evt.type == EventType.MouseDrag)
            {
                dragTarget = GetTargetIndex(rowRects, evt.mousePosition.y);
                HandleUtility.Repaint();
                evt.Use();
                return;
            }

            if (evt.type == EventType.MouseUp)
            {
                dragTarget = GetTargetIndex(rowRects, evt.mousePosition.y);

                if (choicesProp.arraySize > 0)
                {
                    int source = Mathf.Clamp(dragSource, 0, choicesProp.arraySize - 1);
                    int target = Mathf.Clamp(dragTarget, 0, choicesProp.arraySize - 1);

                    if (target != source)
                    {
                        choicesProp.MoveArrayElement(source, target);
                        choicesProp.serializedObject.ApplyModifiedProperties();
                        GUI.changed = true;
                    }
                }

                ResetDrag();
                HandleUtility.Repaint();
                evt.Use();
                return;
            }

            if (evt.type == EventType.Repaint)
            {
                // La línea de inserción debe dibujarse en Repaint para ser visible.
                DrawDropLine(rowRects, dragSource, dragTarget, accent);
                return;
            }

            if (evt.type != EventType.Layout)
                return;
        }

        // ---- Iniciar arrastre ----
        if (evt.type != EventType.MouseDown) return;

        for (int i = 0; i < handleRects.Count; i++)
        {
            if (!handleRects[i].Contains(evt.mousePosition)) continue;

            dragging = true;
            dragSource = i;
            dragTarget = i;
            dragPath = choicesProp.propertyPath;
            dragOwner = choicesProp.serializedObject.targetObject;

            GUIUtility.keyboardControl = 0;
            evt.Use();
            HandleUtility.Repaint();
            break;
        }
    }

    private static int GetTargetIndex(List<Rect> rowRects, float mouseY)
    {
        if (rowRects.Count == 0) return -1;

        for (int i = 0; i < rowRects.Count; i++)
        {
            if (mouseY < rowRects[i].yMax)
                return i;
        }
        return rowRects.Count - 1;
    }

    private static void DrawDropLine(List<Rect> rowRects, int source, int target, Color accent)
    {
        if (rowRects.Count == 0 || target < 0) return;

        target = Mathf.Clamp(target, 0, rowRects.Count - 1);
        Rect row = rowRects[target];
        float lineY = target < source ? row.y - 2f : row.yMax + 1f;

        EditorGUI.DrawRect(new Rect(row.x, lineY, row.width, 2f), accent);
    }

    private static void DrawDragHandle(Rect rect, bool highlighted, Color accent)
    {
        EditorGUI.DrawRect(rect, new Color(0f, 0f, 0f, 0.12f));

        Color color = highlighted
            ? accent
            : new Color(0.62f, 0.63f, 0.68f, 0.85f);

        const float lineWidth = 10f;
        float x = rect.center.x - lineWidth * 0.5f;
        for (int i = 0; i < 3; i++)
        {
            EditorGUI.DrawRect(
                new Rect(x, rect.y + 4f + i * 4f, lineWidth, 1.5f),
                color);
        }

        EditorGUIUtility.AddCursorRect(rect, MouseCursor.Pan);
    }

    private static bool IsSameArray(SerializedProperty choicesProp)
    {
        return choicesProp != null
            && dragPath == choicesProp.propertyPath
            && dragOwner == choicesProp.serializedObject.targetObject;
    }

    private static void ResetDrag()
    {
        dragging = false;
        dragSource = -1;
        dragTarget = -1;
        dragPath = null;
        dragOwner = null;
    }

    // ------------------------------------------------------------------
    //  ADD / REMOVE
    // ------------------------------------------------------------------
    private static void AddChoice(SerializedProperty choicesProp, bool isRoute)
    {
        DialogueDrawerUtility.AddElement(choicesProp, el =>
        {
            var text = el.FindPropertyRelative("choiceText");
            if (text != null) text.stringValue = "";

            var modifiers = el.FindPropertyRelative("modifiers");
            if (modifiers != null) modifiers.ClearArray();

            if (isRoute)
            {
                var sequence = el.FindPropertyRelative("responseSequence");
                if (sequence != null) sequence.objectReferenceValue = null;
            }
            else
            {
                var responseLines = el.FindPropertyRelative("responseLines");
                if (responseLines != null) responseLines.ClearArray();
            }

            el.isExpanded = true;
        });

        choicesProp.isExpanded = true;
        GUI.changed = true;
    }
}
