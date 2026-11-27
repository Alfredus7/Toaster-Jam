using UnityEngine;
using UnityEngine.Serialization;

[System.Serializable]
public abstract class DialogueType { }

[System.Serializable]
public class CharacterInDialogue
{
    [Tooltip("Personaje")]
    public DialogueCharacter character;

    [FormerlySerializedAs("emotion")]
    [Tooltip("Expresión usada para el retrato")]
    public DialogueExpression expression = DialogueExpression.Neutral;
}
[System.Serializable]
public sealed class DialogueLine : DialogueType
{
    public CharacterInDialogue[] characters;

    public int speakerIndex = 0;

    [TextArea(2, 5)]
    public string text;
}

[System.Serializable]
public sealed class ChoiceDialog : DialogueType
{
    public InlineChoice[] choices;
}

[System.Serializable]
public sealed class InlineChoice
{
    [TextArea(1, 2)] public string choiceText;
    [SerializeReference] public DialogueLine[] responseLines;

    public VariableModifier[] modifiers;
}

[System.Serializable]
public sealed class ChoiceRoute : DialogueType
{
    public RouteChoice[] choices;
}

[System.Serializable]
public sealed class RouteChoice
{
    [TextArea(1, 2)] public string choiceText;
    public DialogueSequence responseSequence;
    public VariableModifier[] modifiers;
}

[CreateAssetMenu(fileName = "NewDialogueSequence", menuName = "Dialogue/Sequence")]
public class DialogueSequence : ScriptableObject
{
    [SerializeReference] public DialogueType[] Dialog;
}