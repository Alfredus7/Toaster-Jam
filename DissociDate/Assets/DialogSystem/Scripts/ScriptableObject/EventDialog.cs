using System;
using UnityEngine;

[Serializable]
public abstract class DialogueEvent { }

[Serializable]
public sealed class EventDialog : DialogueType
{
    [SerializeReference] public DialogueEvent dialogueEvent;
}

[Serializable]
public sealed class BackgroundChangeEvent : DialogueEvent
{
    public Sprite background;
    [Min(0f)] public float transitionDuration = 0.5f;
}

[Serializable]
public sealed class MusicChangeEvent : DialogueEvent
{
    public AudioClip music;
    [Min(0f)] public float fadeDuration = 1f;
    public bool loop = true;
}

[Serializable]
public sealed class StopMusicEvent : DialogueEvent
{
    [Min(0f)] public float fadeDuration = 1f;
}

[Serializable]
public sealed class SfxEvent : DialogueEvent
{
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 1f;
    public bool waitUntilFinished = false; // si true, el runner espera a que termine
}

[Serializable]
public sealed class SetVariableEvent : DialogueEvent
{
    public VariableModifier[] modifiers;
}