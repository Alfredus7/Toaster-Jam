using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WeaponInfo_UI : MonoBehaviour
{
    [Header("Ammo")]
    public TMP_Text currentBullets;

    [Header("Icono del arma")]
    public Image weaponIcon;

    private void OnEnable()
    {
        if (EventManager.current == null)
        {
            Debug.LogError("[WeaponInfo_UI] No hay EventManager en la escena.", this);
            return;
        }

        EventManager.current.UpdateBulletsEvent.AddListener(UpdateBullets);
        EventManager.current.CurrentWeaponIconEvent.AddListener(UpdateWeaponIcon);
    }

    private void OnDisable()
    {
        if (EventManager.current == null) return;

        EventManager.current.UpdateBulletsEvent.RemoveListener(UpdateBullets);
        EventManager.current.CurrentWeaponIconEvent.RemoveListener(UpdateWeaponIcon);
    }

    public void UpdateBullets(int newCurrentBullets, int newTotalBullets)
    {
        if (currentBullets == null) return;

        currentBullets.color = newCurrentBullets <= 0 ? Color.red : Color.white;
        currentBullets.text = newCurrentBullets.ToString();
    }

    public void UpdateWeaponIcon(Sprite icon)
    {
        if (weaponIcon == null) return;

        if (icon == null)
        {
            weaponIcon.enabled = false;
            return;
        }

        weaponIcon.enabled = true;
        weaponIcon.sprite = icon;
    }
}