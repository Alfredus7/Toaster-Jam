using UnityEngine;
using UnityEngine.Events;

public class WeaponUnlockReactor : MonoBehaviour
{
    [Header("Variable a observar (Pts_Arsenal)")]
    public DialogueVariable variable;

    [Header("Armas extra en escena (desactivadas inicialmente)")]
    [Tooltip("Índice 0 = se activa con 1 Pt, Índice 1 = con 2 Pts, Índice 2 = con 3 Pts")]
    public GameObject[] extraWeapons = new GameObject[3];

    [Header("Configuración")]
    [Tooltip("Si es true, mantiene activas todas las armas hasta el nivel alcanzado. Si es false, activa solo la correspondiente a ese valor.")]
    public bool cumulativeUnlock = true;

    [Tooltip("Si es true, los puntos se resetean al salir de esta escena (ganes o pierdas), para que no pasen a la siguiente partida.")]
    public bool resetPointsOnSceneExit = true;

    [Header("Eventos opcionales por nivel (0, 1, 2, 3...)")]
    public UnityEvent<int> onArsenalUpdated;

    private bool _isQuitting;

    private void OnEnable()
    {
        if (DialogueVariableManager.Instance != null)
            DialogueVariableManager.Instance.OnValueChanged += OnChanged;
    }

    private void OnDisable()
    {
        if (DialogueVariableManager.Instance != null)
            DialogueVariableManager.Instance.OnValueChanged -= OnChanged;
    }

    private void Start()
    {
        // Aplicar estado inicial al cargar la escena del shooter
        if (variable != null && DialogueVariableManager.Instance != null)
        {
            int currentPoints = DialogueVariableManager.Instance.GetValue(variable);
            UpdateWeapons(currentPoints);
        }
    }

    private void OnApplicationQuit()
    {
        _isQuitting = true;
    }

    private void OnDestroy()
    {
        // Se ejecuta al ganar, perder o salir al menú (cualquier cambio de escena)
        if (!resetPointsOnSceneExit || _isQuitting) return;

        ResetArsenal();
    }

    private void OnChanged(DialogueVariable v, int oldVal, int newVal)
    {
        if (v == variable)
            UpdateWeapons(newVal);
    }

    /// <summary>
    /// Resetea los puntos de arsenal. También puedes llamarlo desde
    /// un UnityEvent (por ejemplo en Game Over o Victoria).
    /// </summary>
    public void ResetArsenal()
    {
        if (variable == null) return;
        if (DialogueVariableManager.Instance == null) return;

        DialogueVariableManager.Instance.ResetVariable(variable);
    }

    public void UpdateWeapons(int ptsArsenal)
    {
        if (extraWeapons == null || extraWeapons.Length == 0) return;

        // Asegura que no haya valores negativos
        int unlockedCount = Mathf.Clamp(ptsArsenal, 0, extraWeapons.Length);

        for (int i = 0; i < extraWeapons.Length; i++)
        {
            if (extraWeapons[i] == null) continue;

            bool shouldBeActive = cumulativeUnlock
                ? (i < unlockedCount)          // Activa 0, 1, 2... hasta ptsArsenal
                : (i == unlockedCount - 1);    // Activa únicamente el arma de ese nivel

            extraWeapons[i].SetActive(shouldBeActive);
        }

        Debug.Log($"[{variable.name} = {ptsArsenal}] Armas extra activadas: {unlockedCount}/{extraWeapons.Length}");
        onArsenalUpdated?.Invoke(ptsArsenal);
    }
}