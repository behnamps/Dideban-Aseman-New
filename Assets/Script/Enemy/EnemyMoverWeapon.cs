using UnityEngine;
using UnityEngine.AI;

public class EnemyMoverWeapon : MonoBehaviour
{
    [Header("Targets")]
    [SerializeField] private Transform moveTarget;
    [SerializeField] private Transform aimTarget;

    [Header("Movement")]
    [SerializeField] private NavMeshAgent agent;
    // انحراف تصادفی کوچک از نقطه‌ی هدف، تا همه‌ی دشمن‌ها روی یک نقطه جمع نشوند
    [SerializeField] private float targetOffsetRadius = 2f;
    // فاصله‌ی اضافه برای اینکه دشمن روی مرز رنج مدام ایست و حرکت نکند
    [SerializeField] private float resumeBuffer = 1.5f;

    [Header("Turret")]
    [SerializeField] private Transform turretHead;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float turretTurnSpeed = 360f;
    // دشمن فقط وقتی شلیک می‌کند که برجک کمتر از این زاویه (درجه) با هدف اختلاف داشته باشد
    // اگر نمی‌خواهی این شرط باشد، عدد را ۱۸۰ بگذار
    [SerializeField] private float maxAimAngle = 8f;

    [Header("Weapon")]
    public EnemyType enemyType;
    public GameObject bullet;

    // این سه مقدار از NewLoader خوانده می‌شوند، عدد اینجا فقط پیش‌فرض اضطراری است
    [SerializeField] private float bulletSpeed;
    [SerializeField] private float distanceRange;
    [SerializeField] private float fireRate;

    // برای خواندن دمیج دشمن و دادنش به گلوله
    private Enemy myDamageReader;

    private Vector3 targetOffset;
    private float fireTimer;
    private float retargetTimer;

    // آیا دشمن داخل رنج است (ایستاده و تیراندازی می‌کند)
    private bool inRange;
    // برای اینکه بفهمیم Start قبلاً اجرا شده یا نه (برای Object Pool)
    private bool started;


    private void Start()
    {
        // گرفتن NavMeshAgent
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        // دریافت اسکریپت دشمن برای آسیب گلوله
        myDamageReader = GetComponentInParent<Enemy>();

        // خواندن رنج و سرعت گلوله و نرخ شلیک از NewLoader
        LoadWeaponData();

        ResetState();
        started = true;
    }


    // هر بار که دشمن از Pool بیرون می‌آید و روشن می‌شود
    private void OnEnable()
    {
        // بار اول Start خودش همه‌چیز را آماده می‌کند
        if (started)
            ResetState();
    }


    // آماده‌سازی دشمن برای «تولد» (هم بار اول، هم بعد از برگشت از Pool)
    private void ResetState()
    {
        inRange = false;
        retargetTimer = 0f;

        // یک هدف جدید انتخاب شود
        SelectTarget();

        // انحراف تصادفی کوچک برای مسیر حرکت
        Vector2 offset = Random.insideUnitCircle * targetOffsetRadius;
        targetOffset = new Vector3(offset.x, 0f, offset.y);

        // اولین شلیک بعد از یک دوره‌ی کامل
        fireTimer = fireRate;

        // مسیر قبلی پاک شود و دشمن آزاد باشد
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.isStopped = false;
        }
    }


    // خواندن مشخصات اسلحه از NewLoader
    private void LoadWeaponData()
    {
        if (NewLoader.i != null)
        {
            var data = NewLoader.i.GetData(enemyType);

            if (data != null)
            {
                distanceRange = data.Range;
                bulletSpeed = data.Bullet_Speed;
                fireRate = data.Fire_Rate;
            }
        }

        // جلوگیری از مقدارهای نامعتبر
        fireRate = Mathf.Max(0.05f, fireRate);
        distanceRange = Mathf.Max(0f, distanceRange);
    }


    private void Update()
    {
        // اگر هدف از بین رفته بود هدف جدید انتخاب شود
        RetargetIfNeeded();

        // چرخاندن برجک به سمت هدف
        RotateTurret();

        // بررسی اینکه به رنج رسیده‌ایم یا نه
        UpdateRangeState();

        // حرکت یا ایستادن
        UpdateMovement();

        // شلیک
        UpdateFiring();
    }


    // انتخاب یک هدف تصادفی
    private void SelectTarget()
    {
        Transform selectedTarget = null;

        if (EnemyTargetBank.Instance != null)
            selectedTarget = EnemyTargetBank.Instance.GetRandomTarget();

        if (IsTargetValid(selectedTarget))
        {
            moveTarget = selectedTarget;
            aimTarget = selectedTarget;
            return;
        }

        // هدف جایگزین از سیستم قبلی
        if (Refs.I != null)
        {
            if (!IsTargetValid(moveTarget))
                moveTarget = Refs.I.PlayerBase;

            if (!IsTargetValid(aimTarget))
                aimTarget = Refs.I.PTPoint;
        }

        // اگر فقط یک هدف معتبر داریم، برای هر دو استفاده شود
        if (!IsTargetValid(aimTarget) && IsTargetValid(moveTarget))
            aimTarget = moveTarget;

        if (!IsTargetValid(moveTarget) && IsTargetValid(aimTarget))
            moveTarget = aimTarget;
    }


    // بررسی معتبر بودن هدف
    private bool IsTargetValid(Transform target)
    {
        return target != null && target.gameObject.activeInHierarchy;
    }


    // اگر هدف از بین رفته یا خاموش شده، هر نیم‌ثانیه یک بار هدف جدید می‌گیریم
    private void RetargetIfNeeded()
    {
        if (IsTargetValid(moveTarget) && IsTargetValid(aimTarget))
            return;

        retargetTimer -= Time.deltaTime;

        if (retargetTimer <= 0f)
        {
            retargetTimer = 0.5f;
            SelectTarget();
        }
    }


    // فاصله‌ی افقی دشمن تا یک نقطه (ارتفاع حساب نمی‌شود)
    private float FlatDistance(Vector3 point)
    {
        Vector3 diff = point - transform.position;
        diff.y = 0f;
        return diff.magnitude;
    }


    // تعیین اینکه دشمن داخل رنج است یا نه
    // وارد شدن به رنج: فاصله <= رنج
    // خارج شدن از رنج: فاصله > رنج + بافر (برای جلوگیری از ایست و حرکت پشت‌سرهم)
    private void UpdateRangeState()
    {
        if (!IsTargetValid(moveTarget))
        {
            inRange = false;
            return;
        }

        float distance = FlatDistance(moveTarget.position);

        if (inRange)
        {
            if (distance > distanceRange + resumeBuffer)
                inRange = false;
        }
        else
        {
            if (distance <= distanceRange)
                inRange = true;
        }
    }


    // حرکت به سمت هدف، یا ایستادن وقتی به رنج رسید
    private void UpdateMovement()
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;

        // داخل رنج: بایست
        if (inRange)
        {
            agent.isStopped = true;
            return;
        }

        if (!IsTargetValid(moveTarget))
            return;

        // خارج از رنج: برو به سمت هدف
        agent.isStopped = false;

        Vector3 destination = moveTarget.position + targetOffset;

        // فقط در صورت تغییر محسوس مقصد، مسیر به‌روز شود
        if (!agent.hasPath ||
            (agent.destination - destination).sqrMagnitude > 0.25f)
        {
            agent.SetDestination(destination);
        }
    }


    // چرخاندن برجک به سمت هدف
    private void RotateTurret()
    {
        if (turretHead == null || !IsTargetValid(aimTarget))
            return;

        Vector3 direction = aimTarget.position - turretHead.position;

        // فقط چرخش افقی برجک
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction);

        turretHead.rotation = Quaternion.RotateTowards(
            turretHead.rotation,
            targetRotation,
            turretTurnSpeed * Time.deltaTime
        );
    }


    // آیا برجک تقریباً رو به هدف است؟
    private bool IsAimed()
    {
        if (turretHead == null || maxAimAngle >= 180f || !IsTargetValid(aimTarget))
            return true;

        Vector3 direction = aimTarget.position - turretHead.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return true;

        Vector3 forward = turretHead.forward;
        forward.y = 0f;

        return Vector3.Angle(forward, direction) <= maxAimAngle;
    }


    // شلیک: فقط وقتی داخل رنج هستیم، برجک رو به هدف است و تایمر تمام شده
    private void UpdateFiring()
    {
        if (Victory.instance == null || !Victory.instance.gameActive)
            return;

        // تایمر پایین می‌آید ولی از صفر پایین‌تر نمی‌رود
        fireTimer = Mathf.Max(0f, fireTimer - Time.deltaTime);

        if (!inRange || !IsTargetValid(aimTarget))
            return;

        if (fireTimer <= 0f && IsAimed())
        {
            Fire();
            fireTimer = fireRate;
        }
    }


    // نقطه خروج گلوله
    private Transform GetFireOrigin()
    {
        if (firePoint != null)
            return firePoint;

        if (turretHead != null)
            return turretHead;

        return transform;
    }


    // ایجاد و شلیک گلوله
    private void Fire()
    {
        if (bullet == null)
            return;

        Transform origin = GetFireOrigin();

        GameObject myBullet = Instantiate(bullet, origin.position, origin.rotation);

        // انتقال قدرت آسیب دشمن به گلوله
        EnemyBullet enemyBullet = myBullet.GetComponent<EnemyBullet>();

        if (enemyBullet != null && myDamageReader != null)
            enemyBullet.myDamage = myDamageReader.damage;

        // حرکت گلوله
        Rigidbody rb = myBullet.GetComponent<Rigidbody>();

        if (rb != null)
            rb.linearVelocity = origin.forward * bulletSpeed;
    }


    // نمایش رنج در Scene View (دایره‌ی آبی = جایی که دشمن می‌ایستد و شلیک می‌کند)
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, distanceRange);
    }
}