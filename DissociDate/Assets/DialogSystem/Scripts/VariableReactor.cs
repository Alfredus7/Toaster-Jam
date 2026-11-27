using TMPro;
using UnityEngine;

public class VariableReactor : MonoBehaviour
{
    [Header("Variable a observar")]
    public DialogueVariable variable;

    [Header("UI (opcional)")]
    public TextMeshProUGUI outputText;

    [Header("Mensajes: índice = valor de la variable")]
    [TextArea]
    public string[] messages = new string[]
    {
        "Todo tranquilo.",              // 0
        "Algo te inquieta...",          // 1
        "La tensión se nota.",          // 2
        "¡Estás al límite!"             // 3+
    };

    void OnEnable()
    {
        if (DialogueVariableManager.Instance != null)
            DialogueVariableManager.Instance.OnValueChanged += OnChanged;
    }

    void OnDisable()
    {
        if (DialogueVariableManager.Instance != null)
            DialogueVariableManager.Instance.OnValueChanged -= OnChanged;
    }

    void Start()
    {
        // Mostrar estado inicial
        if (variable != null && DialogueVariableManager.Instance != null)
            Show(DialogueVariableManager.Instance.GetValue(variable));
    }

    void OnChanged(DialogueVariable v, int oldVal, int newVal)
    {
        if (v == variable) Show(newVal);
    }

    void Show(int value)
    {
        // Elige el mensaje: index = value, pero limitado al último si se pasa
        int index = Mathf.Clamp(value, 0, messages.Length - 1);
        string msg = messages.Length > 0 ? messages[index] : "";

        if (outputText != null) outputText.text = msg;
        Debug.Log($"[{variable.name} = {value}] {msg}");
    }
}