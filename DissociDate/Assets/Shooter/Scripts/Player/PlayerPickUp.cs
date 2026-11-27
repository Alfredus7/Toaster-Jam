using UnityEngine;

public class PlayerPickUp : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        PickUp pickup = other.GetComponent<PickUp>();
        if (pickup == null) return;

        if (pickup.weapon == null) return;

        switch (pickup.weapon.itemType)
        {
            case ItemType.Weapon:
                if (PickUpWeapon(pickup.weapon, pickup.actualBullets))
                    pickup.Picked();
                break;

            case ItemType.Ammunition:
                if (PickUpAmmo(pickup.weapon, pickup.actualBullets) > 0)
                    pickup.Picked();
                break;
        }
    }

    private bool PickUpWeapon(Weapon pickWeapon, int actualBullets)
    {
        PlayerWeaponInventory manager = GetComponent<PlayerWeaponInventory>();
        if (manager == null)
        {
            Debug.LogError("PlayerPickUp: No PlayerWeaponInventory en este GameObject");
            return false;
        }

        return manager.AddOrUpdateWeapon(pickWeapon, actualBullets);
    }

    private int PickUpAmmo(Weapon ammoWeapon, int amount)
    {
        PlayerWeaponInventory manager = GetComponent<PlayerWeaponInventory>();
        if (manager == null) return 0;

        return manager.AddAmmoIfOwned(ammoWeapon, amount);
    }
}