using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dropship: espera, vuela hasta el punto de entrega, se detiene, suelta uno a uno
/// en orden de lista a los enemigos asignados, espera tras el último despliegue y se va.
/// </summary>
public class EnemyShip : MonoBehaviour
{
    [Tooltip("Punto del mundo donde la nave suelta a los enemigos.")]
    [SerializeField] Transform target;

    [Tooltip("Enemigos que lleva la nave a bordo (asignar desde el Inspector, en orden de despliegue).")]
    [SerializeField] EnemyBase[] enemies;

    [Tooltip("Segundos desde el inicio de la escena hasta que la nave zarpa.")]
    [SerializeField] float setSailDelay = 2f;

    [Tooltip("Velocidad de la nave (m/s), tanto de ida como de salida.")]
    [SerializeField] float speed = 10f;

    [Tooltip("Tiempo de espera (en segundos) entre cada enemigo desplegado.")]
    [Min(0f)]
    [SerializeField] float deployInterval = 0.5f;

    [Tooltip("Segundos que espera quieta tras soltar al último enemigo antes de salir.")]
    [Min(0f)]
    [SerializeField] float postDeployDelay = 2f;

    [Tooltip("Segundos que sigue volando después de salir, antes de destruirse.")]
    [SerializeField] float leaveTime = 10f;

    const float ArriveDistance = 0.5f;

    public int EnemiesOnBoardCount => enemies != null ? enemies.Length : 0;

    IEnumerator Start()
    {
        if (target == null)
        {
            Debug.LogWarning($"[EnemyShip] {name}: falta el target.", this);
            yield break;
        }

        List<EnemyBase> validEnemies = new List<EnemyBase>();
        if (enemies != null)
        {
            foreach (var enemy in enemies)
            {
                if (enemy != null)
                    validEnemies.Add(enemy);
            }
        }

        // Vuelo recto en horizontal hacia el punto de entrega
        Vector3 dropPoint = target.position;
        dropPoint.y = transform.position.y;

        Vector3 dir = dropPoint - transform.position;
        if (dir.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(dir);

        yield return new WaitForSeconds(setSailDelay);

        // Ida hasta llegar al punto de entrega (la nave permanece quieta al salir del bucle)
        while ((dropPoint - transform.position).sqrMagnitude > ArriveDistance * ArriveDistance)
        {
            transform.position = Vector3.MoveTowards(
                transform.position, dropPoint, speed * Time.deltaTime);
            yield return null;
        }

        // Despliegue uno a uno en el orden de la lista
        for (int i = 0; i < validEnemies.Count; i++)
        {
            EnemyBase enemy = validEnemies[i];
            if (enemy != null && enemy.IsDormant)
                enemy.Deploy();

            if (i < validEnemies.Count - 1 && deployInterval > 0f)
                yield return new WaitForSeconds(deployInterval);
        }

        // Pausa tras entregar todo antes de despegar
        if (postDeployDelay > 0f)
            yield return new WaitForSeconds(postDeployDelay);

        // Salida: sigue en línea recta y se destruye
        float elapsed = 0f;
        while (elapsed < leaveTime)
        {
            transform.position += transform.forward * speed * Time.deltaTime;
            elapsed += Time.deltaTime;
            yield return null;
        }

        Destroy(gameObject);
    }
}