using System;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public class Bool1Event : UnityEvent<bool> { }

[Serializable]
public class Int2Event : UnityEvent<int, int> { }

[Serializable]
public class String1Sprite1Event : UnityEvent<string, Sprite> { }

[Serializable]
public class Sprite1Event : UnityEvent<Sprite> { }

[Serializable]
public class MovementState1Event : UnityEvent<MovementState> { }   // ← NUEVO

public class EventManager : MonoBehaviour
{
    #region Singleton
    public static EventManager current;

    private void Awake()
    {
        if (current == null) current = this;
        else Destroy(this);
    }
    #endregion

    // Player
    public Bool1Event PlayerMovementEvent = new Bool1Event();
    public MovementState1Event PlayerStateChangedEvent = new MovementState1Event();  // ← NUEVO
    public Bool1Event DamageEnemyEvent = new Bool1Event();

    // Weapons
    public Int2Event UpdateBulletsEvent = new Int2Event();
    public Sprite1Event CurrentWeaponIconEvent = new Sprite1Event();
    public UnityEvent NewGunEvent = new UnityEvent();
    public String1Sprite1Event PickUpEvent = new String1Sprite1Event();
    public UnityEvent PickDownEvent = new UnityEvent();
}