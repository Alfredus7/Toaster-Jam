using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class MediaUtility : MonoBehaviour
{
    [Header("Fondo")]
    [SerializeField] Image backgroundImage;

    [Header("Audio")]
    [SerializeField] AudioSource musicSource;
    [SerializeField] AudioSource sfxSource;

    /// <summary>Ejecuta un evento de fondo, música o SFX. Se puede usar con yield return.</summary>
    public IEnumerator Execute(DialogueEvent evt)
    {
        switch (evt)
        {
            case null:
                yield break;

            case BackgroundChangeEvent bg:
                yield return FadeBackground(bg.background, bg.transitionDuration);
                break;

            case MusicChangeEvent music:
                yield return ChangeMusic(music.music, music.fadeDuration, music.loop);
                break;

            case StopMusicEvent stop:
                yield return FadeOutMusic(stop.fadeDuration);
                break;

            case SfxEvent sfx:
                yield return PlaySfx(sfx.clip, sfx.volume, sfx.waitUntilFinished);
                break;

            default:
                Debug.LogWarning($"[DialogueMedia] Evento no manejado: {evt.GetType().Name}");
                break;
        }
    }

    IEnumerator FadeBackground(Sprite newBg, float duration)
    {
        if (backgroundImage == null) yield break;

        if (duration <= 0f)
        {
            backgroundImage.sprite = newBg;
            backgroundImage.color = Color.white;
            yield break;
        }

        float half = duration * 0.5f;
        Color start = backgroundImage.color;

        // Fade out: alfa 1 → 0
        yield return TweenUtility.Run(half, t =>
            backgroundImage.color = new Color(start.r, start.g, start.b, 1f - t));

        backgroundImage.sprite = newBg;

        // Fade in: alfa 0 → 1
        yield return TweenUtility.Run(half, t =>
            backgroundImage.color = new Color(1f, 1f, 1f, t));

        backgroundImage.color = Color.white;
    }

    IEnumerator ChangeMusic(AudioClip newClip, float duration, bool loop)
    {
        if (musicSource == null) yield break;

        // Si ya suena esta pista, no la reiniciamos
        if (newClip != null && musicSource.clip == newClip && musicSource.isPlaying)
        {
            musicSource.loop = loop;
            yield break;
        }

        float half = duration * 0.5f;

        if (musicSource.isPlaying)
        {
            float startVol = musicSource.volume;
            yield return TweenUtility.Run(half, t =>
                musicSource.volume = Mathf.Lerp(startVol, 0f, t));
            musicSource.Stop();
        }

        if (newClip == null)
        {
            musicSource.volume = 1f;
            yield break;
        }

        musicSource.clip = newClip;
        musicSource.loop = loop;
        musicSource.volume = 0f;
        musicSource.Play();

        yield return TweenUtility.Run(half, t => musicSource.volume = t);
        musicSource.volume = 1f;
    }

    IEnumerator FadeOutMusic(float duration)
    {
        if (musicSource == null || !musicSource.isPlaying) yield break;

        float startVol = musicSource.volume;
        yield return TweenUtility.Run(duration, t =>
            musicSource.volume = Mathf.Lerp(startVol, 0f, t));

        musicSource.Stop();
        musicSource.volume = 1f;
    }

    IEnumerator PlaySfx(AudioClip clip, float volume, bool waitUntilFinished)
    {
        if (sfxSource == null || clip == null) yield break;

        sfxSource.PlayOneShot(clip, volume);

        if (waitUntilFinished)
            yield return new WaitForSeconds(clip.length);
    }
}
