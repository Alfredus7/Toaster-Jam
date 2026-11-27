using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerWeaponInventory : MonoBehaviour
{
    [Header("Starting Loadout")]
    public List<Weapon> startingWeapons = new List<Weapon>();

    [Header("References")]
    public Transform weaponParentSocket;
    public Transform defaultWeaponPosition;
    public Transform aimingPosition;

    [Header("Pickup Switch Lock")]
    [Tooltip("Segundos tras recoger un arma durante los cuales NO se puede cambiar con input.")]
    [SerializeField, Min(0f)] private float pickupSwitchLockDuration = 0.25f;

    public int activeWeaponIndex { get; private set; }

    private readonly List<WeaponController> weaponSlots = new List<WeaponController>();

    private bool isSwitching;
    private float switchLockedUntil;

    private bool IsSwitchLocked => Time.time < switchLockedUntil;

    private void Start()
    {
        activeWeaponIndex = -1;
        foreach (var w in startingWeapons) AddWeapon(w);
        SwitchNextWeapon();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        isSwitching = false;
    }

    // ----- INPUT -----
    public void OnNext(InputValue v)
    {
        if (v.isPressed && !IsSwitchLocked) SwitchNextWeapon();
    }

    public void OnPrevious(InputValue v)
    {
        if (v.isPressed && !IsSwitchLocked) SwitchPreviousWeapon();
    }

    public void OnSwap(InputValue v)
    {
        if (isSwitching || IsSwitchLocked) return;
        float y = v.Get<Vector2>().y;
        if (Mathf.Abs(y) < 0.2f) return;
        if (y > 0f) SwitchPreviousWeapon();
        else SwitchNextWeapon();
    }

    // ----- SWITCHING -----
    public void SwitchWeapon(int index, bool skipDelay = false)
    {
        if (isSwitching || index < 0 || index >= weaponSlots.Count) return;
        if (index == activeWeaponIndex || weaponSlots[index] == null) return;
        StartCoroutine(SwitchWeaponD(index, skipDelay));
    }

    public void SwitchNextWeapon(bool skipDelay = false)
    {
        if (isSwitching || weaponSlots.Count == 0) return;
        int t = FindOccupiedSlot(+1);
        if (t >= 0 && t != activeWeaponIndex) StartCoroutine(SwitchWeaponD(t, skipDelay));
    }

    public void SwitchPreviousWeapon(bool skipDelay = false)
    {
        if (isSwitching || weaponSlots.Count == 0) return;
        int t = FindOccupiedSlot(-1);
        if (t >= 0 && t != activeWeaponIndex) StartCoroutine(SwitchWeaponD(t, skipDelay));
    }

    private int FindOccupiedSlot(int direction)
    {
        int len = weaponSlots.Count;
        if (len == 0) return -1;

        for (int i = 1; i <= len; i++)
        {
            int c = ((activeWeaponIndex + direction * i) % len + len) % len;
            if (weaponSlots[c] != null) return c;
        }
        return -1;
    }

    private IEnumerator SwitchWeaponD(int index, bool skipDelay)
    {
        isSwitching = true;
        if (!skipDelay) yield return new WaitForSeconds(0.5f);

        if (index < 0 || index >= weaponSlots.Count || weaponSlots[index] == null)
        {
            isSwitching = false;
            yield break;
        }

        foreach (var w in weaponSlots)
            if (w != null) w.gameObject.SetActive(false);

        weaponSlots[index].gameObject.SetActive(true);
        activeWeaponIndex = index;

        var wc = weaponSlots[index];

        // Los 3 eventos se disparan juntos → UI recibe icono + balas sincronizados.
        EventManager.current?.NewGunEvent.Invoke();
        EventManager.current?.CurrentWeaponIconEvent.Invoke(wc.weapon.icon);   // ← NUEVO
        EventManager.current?.UpdateBulletsEvent.Invoke(wc.currentAmmo, wc.weapon.maxAmmo);

        isSwitching = false;
    }

    // ----- PICKUP -----
    public bool AddOrUpdateWeapon(Weapon newWeapon, int actualAmmo = -1)
    {
        if (newWeapon == null) return false;

        var existing = FindWeapon(newWeapon);
        if (existing != null)
        {
            int before = existing.currentAmmo;
            existing.SetAmmo(before + (actualAmmo >= 0 ? actualAmmo : newWeapon.maxAmmo));
            int added = existing.currentAmmo - before;

            if (added > 0 && activeWeaponIndex >= 0 && activeWeaponIndex < weaponSlots.Count
                && weaponSlots[activeWeaponIndex] == existing)
                EventManager.current?.UpdateBulletsEvent.Invoke(existing.currentAmmo, existing.weapon.maxAmmo);

            return added > 0;
        }

        int newIndex = AddWeapon(newWeapon, actualAmmo);
        if (newIndex < 0) return false;

        activeWeaponIndex = -1;
        SwitchWeapon(newIndex, true);

        switchLockedUntil = Time.time + pickupSwitchLockDuration;
        return true;
    }

    public int AddAmmoIfOwned(Weapon weapon, int amount)
    {
        var existing = FindWeapon(weapon);
        if (existing == null) return 0;

        int before = existing.currentAmmo;
        existing.SetAmmo(before + amount);
        int added = existing.currentAmmo - before;

        if (added > 0 && activeWeaponIndex >= 0 && activeWeaponIndex < weaponSlots.Count
            && weaponSlots[activeWeaponIndex] == existing)
            EventManager.current?.UpdateBulletsEvent.Invoke(existing.currentAmmo, existing.weapon.maxAmmo);

        return added;
    }

    private WeaponController FindWeapon(Weapon weapon)
    {
        if (weapon == null) return null;
        foreach (var w in weaponSlots)
            if (w != null && w.weapon == weapon) return w;
        return null;
    }

    // ----- ADD -----
    private int AddWeapon(Weapon newWeapon, int actualAmmo = -1)
    {
        if (newWeapon == null) return -1;

        if (newWeapon.equippedPrefab == null)
        {
            Debug.LogError($"[PlayerWeaponInventory] '{newWeapon.name}' no tiene equippedPrefab.", this);
            return -1;
        }

        weaponParentSocket.position = defaultWeaponPosition.position;

        var clone = Instantiate(newWeapon.equippedPrefab, weaponParentSocket);
        var wc = clone.GetComponent<WeaponController>();

        if (wc == null)
        {
            Debug.LogError($"[PlayerWeaponInventory] Prefab '{newWeapon.equippedPrefab.name}' sin WeaponController.", this);
            Destroy(clone);
            return -1;
        }

        wc.Initialize(newWeapon, actualAmmo);
        wc.owner = gameObject;
        wc.gameObject.SetActive(false);

        weaponSlots.Add(wc);
        return weaponSlots.Count - 1;
    }

    // ----- DEBUG -----
    [ContextMenu("Debug Ammo")]
    public void DebugAmmo()
    {
        for (int i = 0; i < weaponSlots.Count; i++)
        {
            var w = weaponSlots[i];
            Debug.Log($"[{i}] {w.weapon.name}: {w.currentAmmo}/{w.weapon.maxAmmo} {(i == activeWeaponIndex ? "(ACTIVA)" : "")}");
        }
    }
}