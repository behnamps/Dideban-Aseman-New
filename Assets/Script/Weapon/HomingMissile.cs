using System.Collections.Generic;
using UnityEngine;

public class HomingMissile : MonoBehaviour
{
    [System.Serializable]
    public class Settings
    {
        [Header("Damage")]
        public float damage = 50f;
        public float blastRadius = 5f;
        public string explosionPoolKey = "homing-explosion";

        [Header("Launch Phase")]
        public float launchSpeed = 20f;
        public float launchTime = 0.5f;
        public float gravityMultiplier = 1f;

        [Header("Homing Phase")]
        public float moveSpeed = 100f;
        [Tooltip("Speed gained per second. Low values = slow to reach moveSpeed")]
        public float acceleration = 200f;
        [Tooltip("Max turn rate in degrees per second")]
        public float turnSpeed = 120f;
        public float maxLifetime = 10f;

        [Header("Hit")]
        public LayerMask hitLayers = ~0;
        [Tooltip("Explode when this close to the target")]
        public float proximityRadius = 1.5f;
        [Tooltip("Aim above the enemy pivot toward its body")]
        public float aimHeightOffset = 1f;
    }

    private static readonly Collider[] overlapBuffer = new Collider[64];
    private static readonly HashSet<Enemy> damagedEnemies = new HashSet<Enemy>();

    private Settings s;
    private Enemy target;
    private float age;
    private Vector3 velocity;
    private bool isTracked;

    // توسط HomingLauncher بعد از Get از پول صدا زده می‌شود
    public void Initialize(Settings settings, Enemy target, Vector3 direction)
    {
        isTracked = true;
        s = settings;
        this.target = target;
        velocity = direction.normalized * s.launchSpeed;
        age = 0f;
    }

    private void Update()
    {
        if (s == null)
            return;

        float dt = Time.deltaTime;
        age += dt;

        if (age >= s.maxLifetime)
        {
            Deactivate();
            return;
        }

        if (age < s.launchTime)
        {
            // مرحله‌ی پرتاب: فقط جاذبه روی سرعت اثر می‌گذارد
            velocity += Physics.gravity * s.gravityMultiplier * dt;
        }
        else if (Steer(dt))
        {
            // به هدف رسید و منفجر شد
            return;
        }

        Vector3 step = velocity * dt;
        float distance = step.magnitude;

        if (distance < 0.0001f)
            return;

        Vector3 direction = step / distance;
        transform.rotation = Quaternion.LookRotation(direction);

        // بررسی برخورد در کل مسیر این فریم
        if (Physics.Raycast(transform.position, direction, out RaycastHit hit,
            distance, s.hitLayers, QueryTriggerInteraction.Ignore))
        {
            Explode(hit.point);
            return;
        }

        transform.position += step;
    }

    // خروجی true یعنی موشک منفجر شد
    private bool Steer(float dt)
    {
        float currentSpeed = Mathf.MoveTowards(velocity.magnitude, s.moveSpeed, s.acceleration * dt);
        Vector3 currentDir = velocity.normalized;

        // اگر هدف مرده یا غیرفعال شده، موشک مستقیم ادامه می‌دهد
        if (target != null && target.gameObject.activeInHierarchy)
        {
            Vector3 aimPoint = target.transform.position + Vector3.up * s.aimHeightOffset;
            Vector3 toTarget = aimPoint - transform.position;

            if (toTarget.sqrMagnitude <= s.proximityRadius * s.proximityRadius)
            {
                Explode(transform.position);
                return true;
            }

            currentDir = Vector3.RotateTowards(
                currentDir,
                toTarget.normalized,
                s.turnSpeed * Mathf.Deg2Rad * dt,
                0f);
        }

        velocity = currentDir * currentSpeed;
        return false;
    }

    private void Explode(Vector3 point)
    {
        if (PM.instance != null)
            PM.instance.Get(s.explosionPoolKey, point, transform.rotation);

        DamageEnemies(point);

        if (DroneAudio.instance != null)
            DroneAudio.instance.Explosion1Sound();

        Deactivate();
    }

    private void DamageEnemies(Vector3 point)
    {
        int count = Physics.OverlapSphereNonAlloc(point, s.blastRadius, overlapBuffer);

        // اگر یک دشمن چند Collider داشته باشد، فقط یک بار آسیب می‌بیند
        damagedEnemies.Clear();

        for (int i = 0; i < count; i++)
        {
            Enemy enemy = overlapBuffer[i].GetComponentInParent<Enemy>();

            if (enemy != null && damagedEnemies.Add(enemy))
                enemy.TakeDamage(s.damage,2f);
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