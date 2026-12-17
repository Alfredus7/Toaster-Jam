using System;
using System.Text;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

[CustomEditor(typeof(DialogueSequence))]
public class DialogueSequenceEditorDrawer : Editor
{
    private const float NodeHeaderHeight = 22f;
    private const float NodeContentGap = 4f;
    private const float NodeBottomGap = 6f;
    private const float StatBarHeight = 24f;

    private SerializedProperty dialogProp;
    private ReorderableList list;

    private void OnEnable()
    {
        dialogProp = serializedObject.FindProperty("Dialog");
        if (dialogProp != null) BuildList();
    }

    private void BuildList()
    {
        list = new ReorderableList(serializedObject, dialogProp,
                                   draggable: true,
                                   displayHeader: true,
                                   displayAddButton: false,
                                   displayRemoveButton: false)
        {
            headerHeight = NodeHeaderHeight,
            drawHeaderCallback = DrawListHeader,
            drawElementCallback = DrawElement,
            elementHeightCallback = GetElementHeight,
        };
    }

    // ================================================================
    //  INSPECTOR
    // ================================================================
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        if (dialogProp == null)
        {
            EditorGUILayout.HelpBox("No se encontró la propiedad 'Dialog'.", MessageType.Error);
            return;
        }
        if (list == null) BuildList();

        DrawBanner();
        EditorGUILayout.Space(6);
        DrawToolbar();
        EditorGUILayout.Space(6);
        DrawStatsBar();
        EditorGUILayout.Space(6);

        if (dialogProp.arraySize == 0)
        {
            DrawEmptyState();
        }
        else
        {
            list.DoLayoutList();
            EditorGUILayout.Space(4);
            DrawBottomAddButton();
        }

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawBanner()
    {
        string title = string.IsNullOrEmpty(target.name) ? "Dialogue Sequence" : target.name;

        Rect rect = GUILayoutUtility.GetRect(0f, 42f, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(rect, DialogueDrawerUtility.CardBg);
        DialogueDrawerUtility.DrawAccent(rect, DialogueDrawerUtility.ChoiceAccent, 4f);
        DialogueDrawerUtility.DrawBorder(rect, DialogueDrawerUtility.BorderColor);

        EditorGUI.LabelField(
            new Rect(rect.x + 12f, rect.y + 4f, Mathf.Max(0f, rect.width - 18f), 12f),
            "DIALOGUE SEQUENCE",
            DialogueDrawerUtility.TinyCaption);
        EditorGUI.LabelField(
            new Rect(rect.x + 12f, rect.y + 14f, Mathf.Max(0f, rect.width - 18f), 22f),
            title,
            DialogueDrawerUtility.HeaderTitle);
    }

    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button(new GUIContent("+ Line", "Add a dialogue line at the end"), GUILayout.Height(26f)))
            AddNodeAtEnd(typeof(DialogueLine));
        if (GUILayout.Button(new GUIContent("+ Choice", "Add an inline choice at the end"), GUILayout.Height(26f)))
            AddNodeAtEnd(typeof(ChoiceDialog));
        if (GUILayout.Button(new GUIContent("+ Route", "Add a route choice at the end"), GUILayout.Height(26f)))
            AddNodeAtEnd(typeof(ChoiceRoute));
        if (GUILayout.Button(new GUIContent("+ Event", "Add an event at the end"), GUILayout.Height(26f)))
            ShowEventTypeMenu(dialogProp.arraySize);
        EditorGUILayout.EndHorizontal();
    }

    private void DrawStatsBar()
    {
        int lines = 0, choices = 0, routes = 0, events = 0, missing = 0, mods = 0;

        for (int i = 0; i < dialogProp.arraySize; i++)
        {
            var el = dialogProp.GetArrayElementAtIndex(i);
            switch (el.managedReferenceValue)
            {
                case DialogueLine: lines++; break;
                case ChoiceDialog cd:
                    choices++;
                    mods += CountChoiceModifiers(cd.choices);
                    break;
                case ChoiceRoute cr:
                    routes++;
                    mods += CountRouteModifiers(cr.choices);
                    break;
                case EventDialog ev:
                    events++;
                    if (ev.dialogueEvent is SetVariableEvent setVar && setVar.modifiers != null)
                        mods += setVar.modifiers.Length;
                    break;
                default:
                    missing++;
                    break;
            }
        }

        var sb = new StringBuilder();
        sb.Append("Nodes ").Append(dialogProp.arraySize);
        sb.Append("   ·   Lines ").Append(lines);
        sb.Append("   ·   Choices ").Append(choices);
        sb.Append("   ·   Routes ").Append(routes);
        if (events > 0) sb.Append("   ·   Events ").Append(events);
        if (mods > 0) sb.Append("   ·   Mods ").Append(mods);
        if (missing > 0) sb.Append("   ·   Invalid ").Append(missing);

        Rect rect = GUILayoutUtility.GetRect(0f, StatBarHeight, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(rect, DialogueDrawerUtility.CardBg);
        DialogueDrawerUtility.DrawAccent(rect, DialogueDrawerUtility.EventAccent, 3f);
        EditorGUI.LabelField(
            new Rect(rect.x + 10f, rect.y, Mathf.Max(0f, rect.width - 16f), rect.height),
            sb.ToString(),
            DialogueDrawerUtility.Mini);
    }

    private static int CountChoiceModifiers(InlineChoice[] choices)
    {
        if (choices == null) return 0;
        int total = 0;
        for (int i = 0; i < choices.Length; i++)
            total += choices[i]?.modifiers?.Length ?? 0;
        return total;
    }

    private static int CountRouteModifiers(RouteChoice[] choices)
    {
        if (choices == null) return 0;
        int total = 0;
        for (int i = 0; i < choices.Length; i++)
            total += choices[i]?.modifiers?.Length ?? 0;
        return total;
    }

    private void DrawEmptyState()
    {
        EditorGUILayout.HelpBox(
            "This dialogue sequence is empty. Use the buttons above or create your first node below.",
            MessageType.Info);

        if (GUILayout.Button(
            new GUIContent("+ Create first node...", "Choose the type of the first node"),
            GUILayout.Height(28f)))
        {
            ShowAddNodeMenu(0);
        }
    }

    private void DrawBottomAddButton()
    {
        if (GUILayout.Button(
            new GUIContent("+ Add node...", "Add a new node at the end"),
            GUILayout.Height(26f)))
        {
            ShowAddNodeMenu(dialogProp.arraySize);
        }
    }

    // ================================================================
    //  REORDERABLE LIST
    // ================================================================
    private void DrawListHeader(Rect rect)
    {
        EditorGUI.DrawRect(rect, DialogueDrawerUtility.CardHeaderBg);
        EditorGUI.LabelField(
            new Rect(rect.x + 8f, rect.y, Mathf.Max(0f, rect.width - 16f), rect.height),
            $"DIALOGUE NODES ({dialogProp.arraySize})",
            DialogueDrawerUtility.SubHeader);

        if (rect.width > 240f)
        {
            const string hint = "Drag to reorder";
            float w = DialogueDrawerUtility.Mini.CalcSize(new GUIContent(hint)).x;
            EditorGUI.LabelField(
                new Rect(rect.xMax - w - 8f, rect.y, w, rect.height),
                hint,
                DialogueDrawerUtility.Mini);
        }
    }

    private float GetElementHeight(int index)
    {
        if (dialogProp == null || index < 0 || index >= dialogProp.arraySize)
            return NodeHeaderHeight;

        var element = dialogProp.GetArrayElementAtIndex(index);
        float propertyH = EditorGUI.GetPropertyHeight(element, true);
        return propertyH + NodeHeaderHeight + NodeContentGap + NodeBottomGap;
    }

    private void DrawElement(Rect rect, int index, bool isActive, bool isFocused)
    {
        if (dialogProp == null || index < 0 || index >= dialogProp.arraySize) return;

        var element = dialogProp.GetArrayElementAtIndex(index);

        Rect headerRect = new(rect.x, rect.y, rect.width, NodeHeaderHeight);
        DrawNodeHeader(headerRect, index, isActive || isFocused);

        float contentH = Mathf.Max(0f, rect.height - NodeHeaderHeight - NodeContentGap - NodeBottomGap);
        Rect contentRect = new(rect.x, rect.y + NodeHeaderHeight + NodeContentGap, rect.width, contentH);
        EditorGUI.PropertyField(contentRect, element, GUIContent.none, true);
    }

    private void DrawNodeHeader(Rect headerRect, int index, bool selected)
    {
        EditorGUI.DrawRect(
            headerRect,
            selected ? DialogueDrawerUtility.NodeHeaderSelectedBg : DialogueDrawerUtility.NodeHeaderBg);
        EditorGUI.DrawRect(
            new Rect(headerRect.x, headerRect.yMax - 1f, headerRect.width, 1f),
            DialogueDrawerUtility.Separator);

        const float dupW = 62f;
        const float delW = 46f;
        const float btnGap = 4f;

        float btnH = headerRect.height - 4f;
        float btnY = headerRect.y + 2f;
        float x = headerRect.xMax - dupW - delW - btnGap - 4f;

        // Etiqueta compacta: Line 1, Line 2, Choice 1, Route 1, Event 1...
        string headerLabel = GetNodeHeaderLabel(index);
        float labelWidth = Mathf.Max(0f, x - headerRect.x - 12f);
        if (labelWidth > 0f)
        {
            EditorGUI.LabelField(
                new Rect(headerRect.x + 8f, headerRect.y, labelWidth, headerRect.height),
                headerLabel,
                DialogueDrawerUtility.SubHeader);
        }

        if (GUI.Button(
            new Rect(x, btnY, dupW, btnH),
            new GUIContent("Duplicate", "Duplicate node"),
            EditorStyles.miniButton))
        {
            DuplicateNode(index);
            return;
        }
        x += dupW + btnGap;

        Color oldBg = GUI.backgroundColor;
        GUI.backgroundColor = new Color(1f, 0.72f, 0.72f, 1f);
        bool delete = GUI.Button(
            new Rect(x, btnY, delW, btnH),
            new GUIContent("Delete", "Delete node"),
            EditorStyles.miniButton);
        GUI.backgroundColor = oldBg;

        if (delete)
            DeleteNode(index);
    }

    private string GetNodeHeaderLabel(int index)
    {
        if (dialogProp == null || index < 0 || index >= dialogProp.arraySize)
            return "";

        var node = dialogProp.GetArrayElementAtIndex(index).managedReferenceValue as DialogueType;
        string category = GetNodeCategory(node);

        int ordinal = 0;
        for (int i = 0; i <= index; i++)
        {
            var other = dialogProp.GetArrayElementAtIndex(i).managedReferenceValue as DialogueType;
            if (GetNodeCategory(other) == category)
                ordinal++;
        }

        return $"{category} {ordinal}";
    }

    private static string GetNodeCategory(DialogueType node)
    {
        return node switch
        {
            DialogueLine => "Line",
            ChoiceDialog => "Choice",
            ChoiceRoute => "Route",
            EventDialog => "Event",
            _ => "Invalid"
        };
    }

    // ================================================================
    //  CREAR / MOVER / DUPLICAR / BORRAR
    // ================================================================
    private void AddNodeAtEnd(Type type)
    {
        InsertNode(type, dialogProp.arraySize, exitGui: true);
    }

    private void InsertNode(Type type, int index, bool exitGui)
    {
        if (dialogProp == null) return;

        var node = CreateNode(type);
        if (node == null) return;

        serializedObject.Update();
        index = Mathf.Clamp(index, 0, dialogProp.arraySize);
        dialogProp.InsertArrayElementAtIndex(index);
        dialogProp.GetArrayElementAtIndex(index).managedReferenceValue = node;
        serializedObject.ApplyModifiedProperties();

        if (exitGui) GUIUtility.ExitGUI();
        else Repaint();
    }

    private static DialogueType CreateNode(Type type)
    {
        if (type == typeof(DialogueLine)) return new DialogueLine();
        if (type == typeof(ChoiceDialog)) return new ChoiceDialog();
        if (type == typeof(ChoiceRoute)) return new ChoiceRoute();

        if (typeof(DialogueEvent).IsAssignableFrom(type))
        {
            var evt = Activator.CreateInstance(type) as DialogueEvent;
            return evt != null ? new EventDialog { dialogueEvent = evt } : null;
        }
        return null;
    }

    private void QueueInsert(int index, Type type)
    {
        EditorApplication.delayCall += () =>
        {
            if (this == null || serializedObject == null || serializedObject.targetObject == null)
                return;
            InsertNode(type, index, exitGui: false);
        };
    }

    private void ShowAddNodeMenu(int insertIndex)
    {
        var menu = new GenericMenu();
        menu.AddItem(new GUIContent("Line"), false, () => QueueInsert(insertIndex, typeof(DialogueLine)));
        menu.AddItem(new GUIContent("Choice"), false, () => QueueInsert(insertIndex, typeof(ChoiceDialog)));
        menu.AddItem(new GUIContent("Route"), false, () => QueueInsert(insertIndex, typeof(ChoiceRoute)));

        AddEventMenuItems(menu, insertIndex, "Event/");

        menu.ShowAsContext();
    }

    private void ShowEventTypeMenu(int insertIndex)
    {
        var menu = new GenericMenu();
        AddEventMenuItems(menu, insertIndex, string.Empty);
        menu.ShowAsContext();
    }

    private void AddEventMenuItems(GenericMenu menu, int insertIndex, string prefix)
    {
        foreach (var t in UnityEditor.TypeCache.GetTypesDerivedFrom<DialogueEvent>())
        {
            if (t.IsAbstract || t.IsGenericTypeDefinition) continue;
            var captured = t;
            menu.AddItem(new GUIContent(prefix + t.Name), false, () => QueueInsert(insertIndex, captured));
        }
    }

    private void DuplicateNode(int index)
    {
        if (dialogProp == null || index < 0 || index >= dialogProp.arraySize) return;

        serializedObject.Update();
        var source = dialogProp.GetArrayElementAtIndex(index).managedReferenceValue as DialogueType;
        if (source == null) return;

        var clone = SerializedReferenceClonerDrawer.DeepClone(source) as DialogueType;
        if (clone == null || ReferenceEquals(clone, source)) return;

        dialogProp.InsertArrayElementAtIndex(index + 1);
        dialogProp.GetArrayElementAtIndex(index + 1).managedReferenceValue = clone;
        serializedObject.ApplyModifiedProperties();
        if (list != null) list.index = index + 1;
        GUIUtility.ExitGUI();
    }

    private void DeleteNode(int index)
    {
        if (dialogProp == null || index < 0 || index >= dialogProp.arraySize) return;

        serializedObject.Update();
        int oldSize = dialogProp.arraySize;
        dialogProp.DeleteArrayElementAtIndex(index);
        if (dialogProp.arraySize == oldSize && index < dialogProp.arraySize)
            dialogProp.DeleteArrayElementAtIndex(index);

        serializedObject.ApplyModifiedProperties();
        if (list != null && dialogProp.arraySize > 0)
            list.index = Mathf.Clamp(index - 1, 0, dialogProp.arraySize - 1);

        GUIUtility.ExitGUI();
    }
}
