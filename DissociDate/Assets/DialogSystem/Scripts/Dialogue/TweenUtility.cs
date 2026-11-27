using System;
using System.Collections;
using UnityEngine;

public static class TweenUtility
{
    /// <summary>Interpola de 0 a 1 durante 'duration' segundos y llama a 'apply' en cada frame.</summary>
    public static IEnumerator Run(float duration, Action<float> apply)
    {
        if (duration <= 0f)
        {
            apply(1f);
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            apply(Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        apply(1f);
    }
}