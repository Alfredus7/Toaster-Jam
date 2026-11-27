using UnityEngine;

public enum ItemType
{
    Weapon,
    Ammunition
}

public class Item : ScriptableObject
{
    [Header("UI")]
    public Sprite icon;

    [Tooltip("Nombre mostrado en UI. NO usar para lógica interna (para eso usá .name).")]
    public string displayName;

    [Header("Common")]
    public ItemType itemType;

    [Tooltip("Prefab del pickup en el mundo. Este GameObject debe tener el componente PickUp.")]
    public GameObject pickupPrefab;
}