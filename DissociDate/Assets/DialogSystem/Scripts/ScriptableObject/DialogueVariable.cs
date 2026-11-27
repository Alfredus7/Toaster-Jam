using UnityEngine;

[CreateAssetMenu(fileName = "NewVariable", menuName = "Dialogue/Variable")]
public class DialogueVariable : ScriptableObject
{
    [Tooltip("Nombre legible para el inspector")]
    public string displayName = "Variable";

    [Tooltip("Valor inicial (al resetear)")]
    public int initialValue = 0;
}
public enum VariableOperation { Add, Subtract, Set }

[System.Serializable]
public class VariableModifier
{
    public DialogueVariable variable;
    public VariableOperation operation = VariableOperation.Add;
    public int amount = 1;

    public override string ToString()
    {
        if (variable == null) return "(null)";
        string op = operation switch
        {
            VariableOperation.Add => "+",
            VariableOperation.Subtract => "-",
            VariableOperation.Set => "=",
            _ => "?"
        };
        return $"{variable.displayName} {op}{amount}";
    }
}
