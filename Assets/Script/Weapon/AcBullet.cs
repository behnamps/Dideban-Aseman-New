using UnityEngine;

public class AcBullet : MonoBehaviour
{
    [Header("Settings")]
    public float gravityMultiplier = 1f;
    public LayerMask hitLayers = ~0;

    [Header("Hit Effect")]
    [SerializeField] private string hitEffectPoolKey = "ac-hit";

    private float damage;
    private float remainingRange;
    private Vector3 velocity;
    private bool isTracked;

    // توسط AutoCannon بعد از Get از پول صدا زده می‌شود
    public void Initialize(float damage, float speed, float range, Vector3 direction)
    {
        isTracked = true;
        this.damage = damage;
        remainingRange = range;
        velocity = direction.normalized * speed;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        Vector3 gravity = Physics.gravity * gravityMultiplier;

        // حرکت این فریم با درنظرگرفتن جاذبه
        Vector3 step = velocity * dt + 0.5f * gravity * dt * dt;
        velocity += gravity * dt;

        float distance = step.magnitude;
        if (distance < 0.0001f)
            return;

        Vector3 direction = step / distance;
        distance = Mathf.Min(distance, remainingRange);

        transform.rotation = Quaternion.LookRotation(direction);

        // بررسی برخورد در کل مسیر این فریم
        if (Physics.Raycast(transform.position, direction, out RaycastHit hit,
            distance, hitLayers, QueryTriggerInteraction.Ignore))
        {
            transform.position = hit.point;
            OnHit(hit);
            return;
        }

        transform.position += direction * distance;
        remainingRange -= distance;

        if (remainingRange <= 0f)
            Deactivate();
    }

    private void OnHit(RaycastHit hit)
    {
        Enemy enemy = hit.collider.GetComponentInParent<Enemy>();
        if (enemy != null)
            enemy.TakeDamage(damage);

        if (PM.instance != null)
            PM.instance.Get(hitEffectPoolKey, hit.point, Quaternion.LookRotation(hit.normal));

        Deactivate();
    }

    private void Deactivate()
    {
        if (isTracked)
        {
            isTracked = false;

            if (RoundManager.Instance != null)
                RoundManager.Instance.CompletePlayerProjectile();
        }

        gameObject.SetActive(false);
    }
}