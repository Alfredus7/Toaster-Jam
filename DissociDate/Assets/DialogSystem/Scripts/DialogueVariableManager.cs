using System.Collections.Generic;
using UnityEngine;

// ============================================================
//  MANAGER — almacena valores, persiste entre escenas,
//  aplica modifiers y LOGUEA los cambios en consola.
// ============================================================
public class DialogueVariableManager : MonoBehaviour
{
    public static DialogueVariableManager Instance { get; private set; }

    private readonly Dictionary<DialogueVariable, int> _values = new();

    /// <summary>(variable, valorAnterior, valorNuevo)</summary>
    public event System.Action<DialogueVariable, int, int> OnValueChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ============================================================
    //  GET / SET
    // ============================================================
    public int GetValue(DialogueVariable v)
    {
        if (v == null) return 0;
        if (_values.TryGetValue(v, out int val)) return val;

        val = v.initialValue;
        _values[v] = val;
        return val;
    }

    public void SetValue(DialogueVariable v, int value)
    {
        if (v == null) return;

        int old = GetValue(v);
        if (old == value) return;

        _values[v] = value;

        LogChange(v, old, value);

        OnValueChanged?.Invoke(v, old, value);
    }

    // ============================================================
    //  RESET
    // ============================================================

    /// <summary>Resetea UNA variable a su valor inicial.</summary>
    public void ResetVariable(DialogueVariable v)
    {
        if (v == null) return;
        SetValue(v, v.initialValue);
    }

    /// <summary>Resetea TODAS las variables a su valor inicial.</summary>
    public void ResetAll()
    {
        var keys = new List<DialogueVariable>(_values.Keys);
        foreach (var k in keys) SetValue(k, k.initialValue);
    }

    // ============================================================
    //  MODIFIERS
    // ============================================================
    public void ApplyModifier(VariableModifier m)
    {
        if (m == null) return;
        if (m.variable == null) return;

        int old = GetValue(m.variable);
        int @new = m.operation switch
        {
            VariableOperation.Add => old + m.amount,
            VariableOperation.Subtract => old - m.amount,
            VariableOperation.Set => m.amount,
            _ => old
        };

        SetValue(m.variable, @new);
    }

    public void ApplyAll(IEnumerable<VariableModifier> mods)
    {
        if (mods == null) return;

        foreach (var m in mods) ApplyModifier(m);
    }

    // ============================================================
    //  LOG
    // ============================================================
    private void LogChange(DialogueVariable v, int oldVal, int newVal)
    {
        int delta = newVal - oldVal;
        string sign = delta >= 0 ? "+" : "";
        string color = delta >= 0 ? "#7CFC7C" : "#FF7C7C";

        Debug.Log(
            $"<color=#9AD7FF>[Dialogue]</color> " +
            $"<b>{v.displayName}</b>: {oldVal} → <b>{newVal}</b> " +
            $"(<color={color}>{sign}{delta}</color>)",
            v);
    }
}