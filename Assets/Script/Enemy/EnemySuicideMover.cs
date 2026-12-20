using UnityEngine;
using UnityEngine.AI;

public class EnemySuicideMover : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private NavMeshAgent agent;

    [Header("Enemy Data")]
    public EnemyType enemyType;

    [Header("Pool Keys")]
    // کلید پارتیکل انفجار توی PM
    [SerializeField] private string explosionPoolKey;
    // کلید مدل نابودشده‌ی همین دشمن توی PM (مثلاً برای تانک ۱)
    [SerializeField] private string wreckPoolKey;

    private Transform target;

    // فاصله‌ای که در آن دشمن منفجر می‌شود (از Range در NewLoader)
    private float explosionRange;
    private float myDamage;
    private int goldReward;

    // آیا اطلاعات از NewLoader خوانده شده است
    private bool dataLoaded;
    private bool exploded;


    private void OnEnable()
    {
        // آماده‌سازی مجدد در صورت استفاده از Object Pool
        exploded = false;
        target = null;
    }


    private void Start()
    {
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        // دشمن انتحاری باید تا نقطه‌ی هدف برود، پس فاصله‌ی توقف صفر است
        if (agent != null)
            agent.stoppingDistance = 0f;

        LoadData();
    }


    // خواندن رنج انفجار، دمیج و پاداش از NewLoader
    // اگر NewLoader هنوز آماده نبود false برمی‌گرداند و فریم بعد دوباره تلاش می‌شود
    private bool LoadData()
    {
        if (dataLoaded)
            return true;

        if (NewLoader.i == null)
            return false;

        var data = NewLoader.i.GetData(enemyType);

        if (data == null)
            return false;

        explosionRange = data.Range;
        myDamage = data.damage;
        goldReward = data.gold_reward;
        dataLoaded = true;

        return true;
    }


    // فاصله‌ی افقی دشمن تا هدف (ارتفاع حساب نمی‌شود)
    private float FlatDistance(Vector3 point)
    {
        Vector3 diff = point - transform.position;
        diff.y = 0f;
        return diff.magnitude;
    }


    private void Update()
    {
        if (exploded)
            return;

        // تا وقتی اطلاعات آماده نشده کاری نکن
        if (!LoadData())
            return;

        // انتخاب هدف جدید در صورت نداشتن هدف یا غیرفعال‌شدن هدف قبلی
        if (target == null || !target.gameObject.activeInHierarchy)
            SelectTarget();

        if (target == null)
            return;

        // رسیدن به فاصله‌ی انفجار
        if (FlatDistance(target.position) <= explosionRange)
        {
            Explode();
            return;
        }

        // حرکت به سمت هدف
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;

            if (!agent.hasPath ||
                (agent.destination - target.position).sqrMagnitude > 0.25f)
            {
                agent.SetDestination(target.position);
            }
        }
    }


    private void SelectTarget()
    {
        if (EnemyTargetBank.Instance != null)
            target = EnemyTargetBank.Instance.GetRandomTarget();
        else
            target = null;
    }


    private void Explode()
    {
        if (exploded)
            return;

        exploded = true;

        // توقف ماشین
        if (agent != null && agent.enabled)
            agent.isStopped = true;

        // ثبت کشته‌شدن و پاداش قبل از دمیج؛ چون ممکن است همین انفجار مرحله را تمام کند.
        if (RoundManager.Instance != null)
            RoundManager.Instance.AddKill(goldReward);
        else
            Debug.LogWarning("EnemySuicideMover: RoundManager instance not found; kill reward was not recorded.", this);

        Player.instance.TakeDamagePlayer(myDamage);

        // صدای انفجار
        if (DroneAudio.instance != null)
            DroneAudio.instance.Explosion1Sound();

        // افکت انفجار و مدل نابودشده از Pool
        if (EnemyPM.instance != null)
        {
            EnemyPM.instance.Get(explosionPoolKey, transform.position, transform.rotation);

            // مدل نابودشده (با AutoDisable بعد از چند ثانیه خاموش می‌شود)
            if (!string.IsNullOrEmpty(wreckPoolKey))
                EnemyPM.instance.Get(wreckPoolKey, transform.position, transform.rotation);
        }

        // ثبت از بین رفتن دشمن در سیستم موج
        if (MissionManager.instance != null)
            MissionManager.instance.OneEnemyDown();

        // غیرفعال‌کردن ماشین
        gameObject.SetActive(false);
    }
}
