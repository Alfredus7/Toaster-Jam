using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ManagerHUD : MonoBehaviour
{
    public WeaponInfo_UI weaponInfo;
    

    private void OnEnable()
    {
        EventManager.current.NewGunEvent.AddListener(EnableWeaponInfo);
        
    }

    private void OnDisable()
    {
        EventManager.current.NewGunEvent.RemoveListener(EnableWeaponInfo);
    }

    public void EnableWeaponInfo()
    {
        weaponInfo.gameObject.SetActive(true);
    }
}
