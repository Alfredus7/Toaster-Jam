using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Expresiones faciales usadas por los retratos de los personajes.
/// Ordenadas por frecuencia de uso en Visual Novels.
/// </summary>
public enum DialogueExpression
{
    // ---- Tier 1: imprescindibles ----
    Neutral = 0,
    Happy = 1,
    Sad = 2,
    Angry = 3,
    Surprised = 4,

    // ---- Tier 2: muy comunes ----
    Thinking = 5,
    Confused = 6,
    Embarrassed = 7,
    Laughing = 8,
    Worried = 9,
    Smug = 10,
    Serious = 11,

    // ---- Tier 3: comunes ----
    Crying = 12,
    Scared = 13,
    Annoyed = 14,
    Excited = 15,
    Tired = 16,
    Determined = 17,
    Shocked = 18,
    Nervous = 19
}

/// <summary>Colores por expresión (usado por el editor).</summary>
public static class DialogueExpressionHelper
{
    public static Color GetColor(DialogueExpression expression)
    {
        switch (expression)
        {
            case DialogueExpression.Neutral: return new Color(0.70f, 0.70f, 0.75f);
            case DialogueExpression.Happy: return new Color(1.00f, 0.85f, 0.30f);
            case DialogueExpression.Sad: return new Color(0.40f, 0.60f, 1.00f);
            case DialogueExpression.Angry: return new Color(1.00f, 0.35f, 0.35f);
            case DialogueExpression.Surprised: return new Color(1.00f, 0.65f, 0.20f);
            case DialogueExpression.Thinking: return new Color(0.55f, 0.85f, 0.60f);
            case DialogueExpression.Confused: return new Color(0.85f, 0.70f, 1.00f);
            case DialogueExpression.Embarrassed: return new Color(1.00f, 0.60f, 0.75f);
            case DialogueExpression.Laughing: return new Color(1.00f, 0.80f, 0.20f);
            case DialogueExpression.Worried: return new Color(0.90f, 0.75f, 0.40f);
            case DialogueExpression.Smug: return new Color(0.80f, 0.55f, 0.95f);
            case DialogueExpression.Serious: return new Color(0.55f, 0.55f, 0.75f);
            case DialogueExpression.Crying: return new Color(0.40f, 0.55f, 0.95f);
            case DialogueExpression.Scared: return new Color(0.60f, 0.55f, 0.85f);
            case DialogueExpression.Annoyed: return new Color(0.95f, 0.50f, 0.40f);
            case DialogueExpression.Excited: return new Color(1.00f, 0.45f, 0.65f);
            case DialogueExpression.Tired: return new Color(0.55f, 0.55f, 0.60f);
            case DialogueExpression.Determined: return new Color(0.90f, 0.40f, 0.30f);
            case DialogueExpression.Shocked: return new Color(1.00f, 0.50f, 0.15f);
            case DialogueExpression.Nervous: return new Color(0.75f, 0.70f, 0.50f);
            default: return Color.gray;
        }
    }
}

[CreateAssetMenu(fileName = "NewCharacter", menuName = "Dialogue/Character")]
public class DialogueCharacter : ScriptableObject
{
    public string characterName;

    [Tooltip("Retrato por defecto / neutro")]
    public Sprite portrait;

    public Material Material;

    [System.Serializable]
    public class Expression
    {
        public DialogueExpression expression = DialogueExpression.Neutral;
        public Sprite sprite;
    }

    [Tooltip("Retratos alternativos según la expresión")]
    public List<Expression> expressions = new List<Expression>();

    public Sprite GetPortrait(DialogueExpression expression)
    {
        if (expression == DialogueExpression.Neutral || expressions == null)
            return portrait;

        foreach (var e in expressions)
        {
            if (e.expression == expression && e.sprite != null)
                return e.sprite;
        }

        return portrait;
    }
}