using System.Collections.Generic;
using UnityEngine;

public class Rocket : MonoBehaviour
{
    [Header("Explosion")]
    public float blastRadius = 5f;
    public LayerMask hitLayers = ~0;
    [SerializeField] private string explosionPoolKey = "rocket-explosion";

    [Header("Gravity (after range ends)")]
    public float gravityMultiplier = 1f;
    public float maxLifetime = 8f;

    [Header("Wobble (visual only)")]
    [Tooltip("Child model of the rocket, not the root")]
    public Transform rocketVisual;
    public float sideAmplitude = 0.5f;
    public float verticalAmplitude = 0.35f;
    public float sideFrequency = 1.5f;      // cycles per second
    public float verticalFrequency = 2.2f;  // cycles per second
    public float wobbleRampTime = 0.3f;
    public float rollSpeed = 350f;

    private static readonly Collider[] overlapBuffer = new Collider[64];
    private static readonly HashSet<Enemy> damagedEnemies = new HashSet<Enemy>();

    private Vector3 visualStartPosition;
    private Quaternion visualStartRotation;

    private float damage;
    private float range;
    private float travelled;
    private float age;
    private float phase;
    private Vector3 velocity;

    private bool explodeAtTarget;
    private Vector3 targetPoint;
    private float targetDistance;
    private bool isTracked;

    private void Awake()
    {
        if (rocketVisual != null)
        {
            visualStartPosition = rocketVisual.localPosition;
            visualStartRotation = rocketVisual.localRotation;
        }
    }

    // توسط RocketLuncher بعد از Get از پول صدا زده می‌شود
    // اگر نشونه‌گیری به سطحی خورده باشد، موشک دقیقاً همانجا منفجر می‌شود
    public void Initialize(float damage, float speed, float range, Vector3 direction,
        bool aimHitSurface, Vector3 targetPoint)
    {
        isTracked = true;
        this.damage = damage;
        this.range = range;
        velocity = direction.normalized * speed;

        explodeAtTarget = aimHitSurface;
        this.targetPoint = targetPoint;
        targetDistance = Vector3.Distance(transform.position, targetPoint);

        travelled = 0f;
        age = 0f;
        phase = Random.Range(0f, Mathf.PI * 2f);

        if (rocketVisual != null)
        {
            rocketVisual.localPosition = visualStartPosition;
            rocketVisual.localRotation = visualStartRotation;
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        age += dt;

        if (age >= maxLifetime)
        {
            Deactivate();
            return;
        }

        // بعد از تموم شدن برد، جاذبه موشک رو پایین می‌کشه
        if (travelled >= range)
            velocity += Physics.gravity * gravityMultiplier * dt;

        Vector3 step = velocity * dt;
        float distance = step.magnitude;

        if (distance < 0.0001f)
            return;

        Vector3 direction = step / distance;
        transform.rotation = Quaternion.LookRotation(direction);

        // بررسی برخورد در کل مسیر این فریم
        if (Physics.Raycast(transform.position, direction, out RaycastHit hit,
            distance, hitLayers, QueryTriggerInteraction.Ignore))
        {
            Explode(hit.point);
            return;
        }

        // رسیدن به نقطه‌ای که نشونه گرفته شده بود
        if (explodeAtTarget && travelled + distance >= targetDistance)
        {
            Explode(targetPoint);
            return;
        }

        transform.position += step;
        travelled += distance;

        UpdateWobble();
    }

    private void UpdateWobble()
    {
        if (rocketVisual == null)
            return;

        float ramp = Mathf.Clamp01(age / Mathf.Max(0.01f, wobbleRampTime));

        float x = Mathf.Sin(age * sideFrequency * Mathf.PI * 2f + phase)
                  * sideAmplitude * ramp;

        float y = Mathf.Cos(age * verticalFrequency * Mathf.PI * 2f + phase * 0.7f)
                  * verticalAmplitude * ramp;

        rocketVisual.localPosition = visualStartPosition + new Vector3(x, y, 0f);
        rocketVisual.Rotate(0f, 0f, rollSpeed * Time.deltaTime, Space.Self);
    }

    private void Explode(Vector3 point)
    {
        if (PM.instance != null)
            PM.instance.Get(explosionPoolKey, point, transform.rotation);

        DamageEnemies(point);

        if (DroneAudio.instance != null)
            DroneAudio.instance.Explosion1Sound();

        Deactivate();
    }

    private void DamageEnemies(Vector3 point)
    {
        int count = Physics.OverlapSphereNonAlloc(point, blastRadius, overlapBuffer);

        // اگر یک دشمن چند Collider داشته باشد، فقط یک بار آسیب می‌بیند
        damagedEnemies.Clear();

        for (int i = 0; i < count; i++)
        {
            Enemy enemy = overlapBuffer[i].GetComponentInParent<Enemy>();

            if (enemy != null && damagedEnemies.Add(enemy))
                enemy.TakeDamage(damage,2f);
        }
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