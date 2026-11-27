using UnityEngine;
using UnityEditor;
using UnityEditorInternal;

[CustomEditor(typeof(DialogueSequence))]
public class DialogueSequenceEditor : Editor
{
    private SerializedProperty dialogProp;
    private ReorderableList list;

    private void OnEnable()
    {
        dialogProp = serializedObject.FindProperty("Dialog");
        BuildList();
    }

    private void BuildList()
    {
        list = new ReorderableList(serializedObject, dialogProp,
                                   draggable: true,
                                   displayHeader: true,
                                   displayAddButton: false,
                                   displayRemoveButton: true)
        {
            drawHeaderCallback = r => EditorGUI.LabelField(r, $"Dialog ({dialogProp.arraySize})"),
            drawElementCallback = DrawElement,
            elementHeightCallback = GetElementHeight,
        };
    }

    private void DrawElement(Rect rect, int index, bool isActive, bool isFocused)
    {
        var element = dialogProp.GetArrayElementAtIndex(index);

        Rect headerRect = new(rect.x, rect.y, rect.width, EditorGUIUtility.singleLineHeight);
        EditorGUI.LabelField(headerRect,
            $"[{index}]   {GetTypeLabel(element)}",
            EditorStyles.boldLabel);

        Rect contentRect = new(
            rect.x,
            rect.y + EditorGUIUtility.singleLineHeight + 2,
            rect.width,
            rect.height - EditorGUIUtility.singleLineHeight - 4);

        EditorGUI.PropertyField(contentRect, element, GUIContent.none, true);
    }

    private float GetElementHeight(int index)
    {
        var element = dialogProp.GetArrayElementAtIndex(index);
        float h = EditorGUI.GetPropertyHeight(element, true);
        if (h < 24f) h = 24f;
        return h + EditorGUIUtility.singleLineHeight + 6f;
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        if (dialogProp == null)
        {
            EditorGUILayout.HelpBox("No se encontró la propiedad 'Dialog'.", MessageType.Error);
            return;
        }

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("+ Line", GUILayout.Height(24))) AddNode(typeof(DialogueLine));
        if (GUILayout.Button("+ Choice", GUILayout.Height(24))) AddNode(typeof(ChoiceDialog));
        if (GUILayout.Button("+ Route", GUILayout.Height(24))) AddNode(typeof(ChoiceRoute));
        if (GUILayout.Button("+ Event", GUILayout.Height(24))) ShowAddEventMenu();
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);

        // --- Estadísticas ---
        int lines = 0, choices = 0, routes = 0, events = 0, empty = 0;
        for (int i = 0; i < dialogProp.arraySize; i++)
        {
            switch (dialogProp.GetArrayElementAtIndex(i).managedReferenceValue)
            {
                case DialogueLine: lines++; break;
                case ChoiceDialog: choices++; break;
                case ChoiceRoute: routes++; break;
                case EventDialog: events++; break;
                default: empty++; break;
            }
        }

        int totalMods = CountTotalModifiers();

        EditorGUILayout.LabelField(
            $"Total: {dialogProp.arraySize}    Lines: {lines}"
            + $"    Choices: {choices}    Routes: {routes}"
            + (events > 0 ? $"    Events: {events}" : "")
            + (totalMods > 0 ? $"    Mods: {totalMods}" : "")
            + (empty > 0 ? $"    Invalid: {empty}" : ""),
            EditorStyles.miniLabel);

        EditorGUILayout.Space(4);
        list.DoLayoutList();

        serializedObject.ApplyModifiedProperties();
    }

    private int CountTotalModifiers()
    {
        int total = 0;
        for (int i = 0; i < dialogProp.arraySize; i++)
        {
            var el = dialogProp.GetArrayElementAtIndex(i);
            var choicesProp = el.FindPropertyRelative("choices");
            if (choicesProp == null) continue;

            for (int j = 0; j < choicesProp.arraySize; j++)
            {
                var choice = choicesProp.GetArrayElementAtIndex(j);
                var modsProp = choice.FindPropertyRelative("modifiers");
                if (modsProp != null) total += modsProp.arraySize;
            }
        }
        return total;
    }

    private void AddNode(System.Type type)
    {
        serializedObject.Update();
        int idx = dialogProp.arraySize;
        dialogProp.InsertArrayElementAtIndex(idx);
        dialogProp.GetArrayElementAtIndex(idx).managedReferenceValue =
            System.Activator.CreateInstance(type);
        serializedObject.ApplyModifiedProperties();
        GUIUtility.ExitGUI();
    }

    // ------------------------------------------------------------------
    //  EVENT
    // ------------------------------------------------------------------
    private void ShowAddEventMenu()
    {
        var menu = new GenericMenu();
        var types = UnityEditor.TypeCache.GetTypesDerivedFrom<DialogueEvent>();
        foreach (var t in types)
        {
            if (t.IsAbstract || t.IsGenericTypeDefinition) continue;
            var captured = t;
            // Diferimos al próximo frame: el callback del menú corre fuera de OnGUI,
            // así que no podemos tocar SerializedObject ni llamar ExitGUI aquí.
            menu.AddItem(new GUIContent(t.Name), false, () =>
                EditorApplication.delayCall += () => AddEventNode(captured));
        }
        menu.ShowAsContext();
    }

    private void AddEventNode(System.Type eventType)
    {
        // El editor pudo destruirse entre el click del menú y el delayCall
        if (this == null || serializedObject == null || serializedObject.targetObject == null)
            return;

        serializedObject.Update();
        int idx = dialogProp.arraySize;
        dialogProp.InsertArrayElementAtIndex(idx);

        var evtDialog = new EventDialog
        {
            dialogueEvent = (DialogueEvent)System.Activator.CreateInstance(eventType)
        };

        dialogProp.GetArrayElementAtIndex(idx).managedReferenceValue = evtDialog;
        serializedObject.ApplyModifiedProperties();

        // NO llamar GUIUtility.ExitGUI() acá: no estamos dentro de OnGUI.
        Repaint();
    }

    private static string GetTypeLabel(SerializedProperty element)
    {
        if (element.propertyType != SerializedPropertyType.ManagedReference)
            return "?";

        if (element.managedReferenceValue == null)
            return "<sin tipo>";

        return element.managedReferenceValue switch
        {
            DialogueLine => "Line",
            ChoiceDialog => "Choice",
            ChoiceRoute => "Route",
            EventDialog e => $"Event ({e.dialogueEvent?.GetType().Name ?? "none"})",
            var v => v?.GetType().Name ?? "?"
        };
    }
}