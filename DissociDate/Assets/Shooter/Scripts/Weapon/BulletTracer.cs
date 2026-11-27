using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class BulletTracer : MonoBehaviour
{
    [SerializeField] private float duration = 0.05f;

    private LineRenderer lr;
    private float timer;

    private void Awake()
    {
        lr = GetComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.positionCount = 2;
        timer = duration;
    }

    public void Init(Vector3 start, Vector3 end)
    {
        transform.SetParent(null);
        lr.SetPosition(0, start);
        lr.SetPosition(1, end);
        timer = duration;
    }

    private void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0f)
            Destroy(gameObject);
    }
}