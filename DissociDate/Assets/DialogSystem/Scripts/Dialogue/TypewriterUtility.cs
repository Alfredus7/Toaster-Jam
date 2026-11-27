using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class TypewriterUtility
{
    public bool IsTyping { get; private set; }
    public string FullText { get; private set; } = "";

    private readonly Dictionary<float, WaitForSeconds> waitCache = new();

    public IEnumerator Play(string text, TextMeshProUGUI target, float typingSpeed)
    {
        FullText = text ?? "";
        IsTyping = true;

        if (target == null)
        {
            IsTyping = false;
            yield break;
        }

        // Asignamos el texto completo y medimos los caracteres visibles.
        target.maxVisibleCharacters = int.MaxValue;
        target.text = FullText;
        target.ForceMeshUpdate();

        int total = target.textInfo.characterCount;
        target.maxVisibleCharacters = 0;

        for (int i = 1; i <= total; i++)
        {
            target.maxVisibleCharacters = i;
            char c = target.textInfo.characterInfo[i - 1].character;
            yield return GetWait(typingSpeed * GetPauseFactor(c));
        }

        IsTyping = false;
    }

    /// <summary>Muestra el texto completo al instante (skip).</summary>
    public void Finish(TextMeshProUGUI target)
    {
        if (target != null) target.maxVisibleCharacters = int.MaxValue;
        IsTyping = false;
    }

    /// <summary>Limpia el estado al iniciar o terminar un diálogo.</summary>
    public void Reset()
    {
        IsTyping = false;
        FullText = "";
    }

    WaitForSeconds GetWait(float seconds)
    {
        if (!waitCache.TryGetValue(seconds, out var wait))
        {
            wait = new WaitForSeconds(seconds);
            waitCache[seconds] = wait;
        }
        return wait;
    }

    static float GetPauseFactor(char c) => c switch
    {
        '…' => 7f,
        '—' or '-' => 5f,
        '.' or '!' or '?' => 3f,
        ',' => 2f,
        _ => 1f
    };
}