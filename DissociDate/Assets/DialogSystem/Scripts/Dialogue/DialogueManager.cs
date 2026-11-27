using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class DialogueManager : MonoBehaviour
{
    [Header("Referencias UI")]
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI dialogueText;
    public TextMeshProUGUI speedLabel;

    [Header("Medios (fondo, música, SFX)")]
    [SerializeField] MediaUtility media;

    [Header("Personajes (contenedor de retratos)")]
    public Transform charactersContainer;
    public GameObject characterImagePrefab;
    public Color speakerColor = Color.white;
    public Color noSpeakerColor = new Color(0.55f, 0.55f, 0.55f, 1f);

    [Header("UI de Opciones")]
    public Transform choicesContainer;
    public GameObject choiceButtonPrefab;

    [Header("Configuración")]
    public DialogueSequence currentDialogue;
    public float typingSpeed = 0.03f;
    public float autoDelay = 1f;
    public float[] speedMultipliers = { 1f, 2f, 4f };

    [Header("Eventos")]
    public UnityEvent OnDialogueEnd;

    // ---- colaboradores ----
    private readonly TypewriterUtility typewriter = new();

    // ---- estado ----
    private DialogueType[] activeDialog;
    private int currentIndex;
    private bool isActive;
    private bool isWaitingForChoice;
    private bool isRunningEvent;
    private bool autoMode;
    private int currentSpeedIndex;
    private Coroutine flowCoroutine;
    private Coroutine autoAdvanceCoroutine;

    private struct ReturnPoint
    {
        public DialogueSequence sequence;
        public DialogueType[] dialog;
        public int index;
    }

    private readonly Stack<ReturnPoint> returnStack = new();
    private readonly List<GameObject> spawnedChoiceButtons = new();
    private readonly List<Image> portraits = new();

    public float CurrentSpeedMultiplier =>
        HasItems(speedMultipliers)
            ? speedMultipliers[Mathf.Clamp(currentSpeedIndex, 0, speedMultipliers.Length - 1)]
            : 1f;

    private bool CanAutoAdvance =>
        autoMode && isActive && !isWaitingForChoice && !isRunningEvent && !typewriter.IsTyping;

    void Start()
    {
        UpdateSpeedLabel();
        if (currentDialogue != null) StartDialogue(currentDialogue);
        else Debug.LogWarning("[DialogueManager] No hay diálogo asignado al iniciar.");
    }

    // ============================================================
    //  INICIO
    // ============================================================
    public void StartDialogue(DialogueSequence dialogue)
    {
        if (dialogue == null)
        {
            Debug.LogError("[DialogueManager] StartDialogue: dialogue es null.");
            return;
        }

        StopFlowCoroutine();
        StopAutoAdvance();
        typewriter.Reset();
        returnStack.Clear();
        ClearChoices();
        ClearScene();

        currentDialogue = dialogue;
        activeDialog = dialogue.Dialog;
        currentIndex = 0;
        isActive = true;
        isWaitingForChoice = false;
        isRunningEvent = false;
        autoMode = false;

        ShowCurrentDialog();
    }

    // ============================================================
    //  NODO ACTUAL
    // ============================================================
    void ShowCurrentDialog()
    {
        if (activeDialog == null || activeDialog.Length == 0)
        {
            Debug.LogWarning("[DialogueManager] Secuencia vacía.");
            EndDialogue();
            return;
        }
        if (currentIndex < 0 || currentIndex >= activeDialog.Length)
        {
            Debug.LogError($"[DialogueManager] currentIndex fuera de rango: {currentIndex}/{activeDialog.Length}.");
            EndDialogue();
            return;
        }

        var dialog = activeDialog[currentIndex];
        if (dialog == null)
        {
            Debug.LogError($"[DialogueManager] Diálogo null en índice {currentIndex}.");
            EndDialogue();
            return;
        }

        StopFlowCoroutine();
        typewriter.Reset();   // evita que IsTyping quede en true al cambiar de nodo
        ClearChoices();
        isWaitingForChoice = false;

        if (dialog is DialogueLine line) SetupLine(line);

        flowCoroutine = StartCoroutine(PlayDialog(dialog));
    }

    void SetupLine(DialogueLine line)
    {
        var chars = line.characters ?? Array.Empty<CharacterInDialogue>();
        int speakerIdx = (line.speakerIndex >= 0 && line.speakerIndex < chars.Length)
            ? line.speakerIndex
            : -1;

        SetSpeakerName(speakerIdx >= 0 ? chars[speakerIdx]?.character?.characterName : "");

        int shown = 0;
        for (int i = 0; i < chars.Length; i++)
        {
            var cid = chars[i];
            if (cid?.character == null) continue;

            var img = GetPortrait(shown++);
            if (img == null) continue;

            img.sprite = cid.character.GetPortrait(cid.expression);
            img.color = (i == speakerIdx) ? speakerColor : noSpeakerColor;
            img.preserveAspect = true;
            img.material = cid.character.Material;   // null usa el material por defecto
            img.gameObject.SetActive(true);
        }

        // Oculta los retratos que sobran de una línea anterior.
        for (int i = shown; i < portraits.Count; i++)
            portraits[i].gameObject.SetActive(false);
    }

    void SetSpeakerName(string n)
    {
        if (nameText != null) nameText.text = n ?? "";
    }

    // ============================================================
    //  CORRUTINA DE FLUJO
    // ============================================================
    IEnumerator PlayDialog(DialogueType dialog)
    {
        switch (dialog)
        {
            case EventDialog ev:
                isRunningEvent = true;
                yield return ExecuteEvent(ev.dialogueEvent);
                isRunningEvent = false;
                yield return null;   // corta la recursión síncrona
                NextDialog();
                yield break;

            case ChoiceDialog cd:
                if (HasItems(cd.choices)) ShowInlineChoices(cd.choices);
                else { yield return null; NextDialog(); }
                yield break;

            case ChoiceRoute cr:
                if (HasItems(cr.choices)) ShowRouteChoices(cr.choices);
                else { yield return null; NextDialog(); }
                yield break;

            case DialogueLine line when !string.IsNullOrEmpty(line.text) && dialogueText != null:
                yield return typewriter.Play(line.text, dialogueText, typingSpeed / CurrentSpeedMultiplier);
                break;
        }

        flowCoroutine = null;
        if (CanAutoAdvance) StartAutoAdvance();
    }

    // ============================================================
    //  EVENTOS
    // ============================================================
    IEnumerator ExecuteEvent(DialogueEvent evt)
    {
        if (evt == null) yield break;

        // Variables: no es audio ni imagen, lo gestiona el manager
        if (evt is SetVariableEvent setVar)
        {
            ApplyModifiers(setVar.modifiers);
            yield break;
        }

        // Fondo, música y SFX: delegado a DialogueMedia
        if (media != null)
            yield return media.Execute(evt);
    }

    static void ApplyModifiers(VariableModifier[] modifiers)
    {
        if (!HasItems(modifiers)) return;
        if (DialogueVariableManager.Instance != null)
            DialogueVariableManager.Instance.ApplyAll(modifiers);
    }

    // ============================================================
    //  RETRATOS (reciclados, no se destruyen)
    // ============================================================
    Image GetPortrait(int index)
    {
        while (portraits.Count <= index)
        {
            if (charactersContainer == null || characterImagePrefab == null) return null;

            var go = Instantiate(characterImagePrefab, charactersContainer);
            var img = go.GetComponent<Image>() ?? go.GetComponentInChildren<Image>();
            if (img == null)
            {
                Debug.LogError("[DialogueManager] characterImagePrefab necesita un componente Image.");
                Destroy(go);
                return null;
            }

            go.SetActive(false);
            portraits.Add(img);
        }
        return portraits[index];
    }

    void ClearScene()
    {
        foreach (var img in portraits)
            if (img != null) img.gameObject.SetActive(false);
    }

    // ============================================================
    //  OPCIONES
    // ============================================================
    void ShowInlineChoices(InlineChoice[] choices)
    {
        var texts = Array.ConvertAll(choices, c => c?.choiceText ?? "");
        ShowChoices(texts, SelectInline);
    }

    void ShowRouteChoices(RouteChoice[] choices)
    {
        var texts = Array.ConvertAll(choices, c => c?.choiceText ?? "");
        ShowChoices(texts, SelectRoute);
    }

    void ShowChoices(string[] texts, Action<int> onSelect)
    {
        if (choicesContainer == null || choiceButtonPrefab == null)
        {
            Debug.LogError("[DialogueManager] Faltan choicesContainer o choiceButtonPrefab.");
            return;
        }

        StopAutoAdvance();
        isWaitingForChoice = true;
        ClearChoices();
        choicesContainer.gameObject.SetActive(true);

        for (int i = 0; i < texts.Length; i++)
        {
            int captured = i;
            var go = Instantiate(choiceButtonPrefab, choicesContainer);
            spawnedChoiceButtons.Add(go);

            var txt = go.GetComponentInChildren<TextMeshProUGUI>();
            if (txt != null) txt.text = texts[i];

            var btn = go.GetComponent<Button>();
            if (btn != null) btn.onClick.AddListener(() => onSelect(captured));
        }
    }

    void SelectInline(int index)
    {
        if (!TryGetCurrent(out ChoiceDialog cd)) return;
        if (!HasItems(cd.choices) || index < 0 || index >= cd.choices.Length) return;

        var choice = cd.choices[index];
        ResolveChoice(choice.modifiers);
        EnterResponse(null, choice.responseLines);
    }

    void SelectRoute(int index)
    {
        if (!TryGetCurrent(out ChoiceRoute cr)) return;
        if (!HasItems(cr.choices) || index < 0 || index >= cr.choices.Length) return;

        var choice = cr.choices[index];
        ResolveChoice(choice.modifiers);
        EnterResponse(choice.responseSequence, choice.responseSequence?.Dialog);
    }

    void ResolveChoice(VariableModifier[] modifiers)
    {
        ClearChoices();
        isWaitingForChoice = false;
        ApplyModifiers(modifiers);
    }

    /// <summary>Entra en una rama de respuesta y guarda el punto de retorno.</summary>
    void EnterResponse(DialogueSequence sequence, DialogueType[] lines)
    {
        if (!HasItems(lines))
        {
            NextDialog();
            return;
        }

        returnStack.Push(new ReturnPoint
        {
            sequence = currentDialogue,
            dialog = activeDialog,
            index = currentIndex + 1
        });

        currentDialogue = sequence;
        activeDialog = lines;
        currentIndex = 0;
        ShowCurrentDialog();
    }

    bool TryGetCurrent<T>(out T node) where T : DialogueType
    {
        node = null;
        if (activeDialog == null || currentIndex < 0 || currentIndex >= activeDialog.Length) return false;
        node = activeDialog[currentIndex] as T;
        return node != null;
    }

    void ClearChoices()
    {
        foreach (var go in spawnedChoiceButtons)
            if (go != null) Destroy(go);
        spawnedChoiceButtons.Clear();

        if (choicesContainer != null)
            choicesContainer.gameObject.SetActive(false);
    }

    // ============================================================
    //  AVANCE
    // ============================================================
    public void OnJump(InputValue value)
    {
        if (!value.isPressed) return;   // ignora el release
        NextDialog();
    }

    public void AdvanceLine() => NextDialog();

    public void NextDialog()
    {
        if (!isActive || isWaitingForChoice || isRunningEvent) return;
        if (activeDialog == null)
        {
            EndDialogue();
            return;
        }

        if (typewriter.IsTyping)
        {
            SkipTyping();
            if (autoMode) StartAutoAdvance();
            return;
        }

        StopAutoAdvance();
        currentIndex++;

        // Sube por la pila de retornos mientras la secuencia actual esté agotada
        while (currentIndex >= activeDialog.Length)
        {
            if (returnStack.Count == 0)
            {
                EndDialogue();
                return;
            }

            var ret = returnStack.Pop();
            currentDialogue = ret.sequence;
            activeDialog = ret.dialog;
            currentIndex = ret.index;
        }

        ShowCurrentDialog();
    }

    void SkipTyping()
    {
        StopFlowCoroutine();
        typewriter.Finish(dialogueText);
    }

    // ============================================================
    //  AUTO / VELOCIDAD
    // ============================================================
    public void ToggleAuto()
    {
        autoMode = !autoMode;

        if (autoMode)
        {
            if (typewriter.IsTyping) SkipTyping();
            if (CanAutoAdvance) StartAutoAdvance();
        }
        else
        {
            StopAutoAdvance();
        }

        Log($"Auto {(autoMode ? "ON" : "OFF")}");
    }

    public void VelocityDialog()
    {
        if (!HasItems(speedMultipliers)) return;

        currentSpeedIndex = (currentSpeedIndex + 1) % speedMultipliers.Length;
        UpdateSpeedLabel();
        autoMode = true;

        if (typewriter.IsTyping) SkipTyping();
        if (CanAutoAdvance) StartAutoAdvance();

        Log($"Velocidad x{CurrentSpeedMultiplier} — Auto: {autoMode}");
    }

    void StartAutoAdvance()
    {
        StopAutoAdvance();
        autoAdvanceCoroutine = StartCoroutine(AutoAdvance());
    }

    IEnumerator AutoAdvance()
    {
        yield return new WaitForSeconds(autoDelay / Mathf.Max(0.0001f, CurrentSpeedMultiplier));
        autoAdvanceCoroutine = null;

        if (CanAutoAdvance) NextDialog();
    }

    void StopAutoAdvance()
    {
        if (autoAdvanceCoroutine != null)
        {
            StopCoroutine(autoAdvanceCoroutine);
            autoAdvanceCoroutine = null;
        }
    }

    void UpdateSpeedLabel()
    {
        if (speedLabel != null) speedLabel.text = $"x{CurrentSpeedMultiplier}";
    }

    // ============================================================
    //  FIN / UTILIDADES
    // ============================================================
    void EndDialogue()
    {
        StopFlowCoroutine();
        StopAutoAdvance();
        typewriter.Reset();

        isActive = false;
        isWaitingForChoice = false;
        isRunningEvent = false;
        autoMode = false;
        returnStack.Clear();

        ClearChoices();
        ClearScene();

        Log("Fin del diálogo");
        OnDialogueEnd?.Invoke();
    }

    void StopFlowCoroutine()
    {
        if (flowCoroutine != null)
        {
            StopCoroutine(flowCoroutine);
            flowCoroutine = null;
        }
    }

    static bool HasItems<T>(T[] array) => array != null && array.Length > 0;

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    static void Log(string message) => Debug.Log($"[DialogueManager] {message}");
}