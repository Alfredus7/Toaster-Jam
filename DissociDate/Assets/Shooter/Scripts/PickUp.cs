using UnityEngine;

public class PickUp : MonoBehaviour
{
    [Tooltip("Item que representa este pickup. Para armas, el arma completa. " +
             "Para munición, el arma a la que alimenta.")]
    public Weapon weapon;

    [Tooltip("Balas actuales del pickup. Si es -1, se inicializa a weapon.maxAmmo en Awake. " +
             "Usá Setup() para valores distintos (ej. arma con 3 balas).")]
    public int actualBullets { get; private set; } = -1;

    private void Awake()
    {
        if (weapon == null)
        {
            Debug.LogError("[PickUp] weapon no asignado en " + name, this);
            return;
        }

        if (actualBullets < 0)
            actualBullets = weapon.maxAmmo;
    }

    /// <summary>Configura el pickup con una cantidad específica de balas.</summary>
    public void Setup(int bullets)
    {
        actualBullets = Mathf.Max(0, bullets);
    }

    public void Picked()
    {
        Destroy(gameObject);
    }

    private void Update()
    {
        if (transform.position.y <= -20f)
            Destroy(gameObject);
    }
}