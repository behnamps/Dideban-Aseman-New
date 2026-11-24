using UnityEngine;

// سیستم مرکزی ریکویل و لرزش دوربین
// این اسکریپت رو روی آبجکت «کامرا شیک» بذار (نه روی خود دوربین)
public class CameraRecoilSystem : MonoBehaviour
{
    // دسترسی راحت از همه‌ی سلاح‌ها
    public static CameraRecoilSystem Instance { get; private set; }

    [Header("تنظیمات لرزش")]
    // سرعت نوسان لرزش
    public float shakeFrequency = 25f;
    // حداکثر زاویه‌ی لرزش (درجه)
    public float shakeMaxAngle = 2f;
    // سرعت از بین رفتن لرزش
    public float shakeDecay = 2f;

    // مقدار اضافه‌ی FOV که اسکریپت زوم می‌خونه و روی FOV خودش جمع می‌کنه
    // این اسکریپت دیگه خودش FOV رو نمی‌نویسه
    public float FovOffset => currentFov;

    // موقعیت و چرخش اولیه که همیشه به آن برمی‌گردیم
    private Vector3 baseLocalPos;
    private Quaternion baseLocalRot;

    // مقدار هدف لگد (چرخش، عقب‌رفتن، FOV)
    private Vector3 targetRot;
    private float targetBack;
    private float targetFov;

    // مقدار فعلی لگد که آرام به هدف می‌رسد
    private Vector3 currentRot;
    private float currentBack;
    private float currentFov;

    // سرعت‌های آخرین سلاح برای نرم حرکت کردن
    private float snappiness = 20f;
    private float returnSpeed = 8f;

    // میزان لرزش فعلی (بین صفر و یک)
    private float trauma;
    // عدد تصادفی ثابت برای هر اجرا تا لرزش یکنواخت نباشد
    private float seed;

    void Awake()
    {
        Instance = this;
        baseLocalPos = transform.localPosition;
        baseLocalRot = transform.localRotation;
        seed = Random.value * 100f;
    }

    // این تابع را سلاح‌ها بعد از هر شلیک صدا می‌زنند
    public void Fire(RecoilProfile p)
    {
        if (p == null) return;

        // لگد به سمت بالا، با کمی چپ و راست و کج شدن تصادفی
        targetRot += new Vector3(
            -p.pitchKick,
            Random.Range(-p.yawKick, p.yawKick),
            Random.Range(-p.rollKick, p.rollKick)
        );

        targetBack += p.backKick;
        targetFov += p.fovKick;

        // لرزش اضافه می‌شود ولی از یک بیشتر نمی‌شود
        trauma = Mathf.Clamp01(trauma + p.shake);

        // سرعت‌های این سلاح را ذخیره می‌کنیم
        snappiness = p.snappiness;
        returnSpeed = p.returnSpeed;
    }

    // برای انفجار و ضربه‌های بزرگ (مثلاً وقتی دشمن به تو می‌زند)
    public void AddShake(float amount)
    {
        trauma = Mathf.Clamp01(trauma + amount);
    }

    void Update()
    {
        float dt = Time.deltaTime;

        // مرحله اول: هدف آرام به صفر برمی‌گردد
        targetRot = Vector3.Lerp(targetRot, Vector3.zero, returnSpeed * dt);
        targetBack = Mathf.Lerp(targetBack, 0f, returnSpeed * dt);
        targetFov = Mathf.Lerp(targetFov, 0f, returnSpeed * dt);

        // مرحله دوم: مقدار فعلی به سمت هدف می‌رود (حس ضربه از اینجا می‌آید)
        currentRot = Vector3.Lerp(currentRot, targetRot, snappiness * dt);
        currentBack = Mathf.Lerp(currentBack, targetBack, snappiness * dt);
        currentFov = Mathf.Lerp(currentFov, targetFov, snappiness * dt);

        // لرزش با نویز پرلین؛ توان دو باعث می‌شود لرزش کم نامحسوس و لرزش زیاد قوی باشد
        float s = trauma * trauma;
        float t = Time.time * shakeFrequency;
        Vector3 shakeRot = new Vector3(
            (Mathf.PerlinNoise(seed, t) - 0.5f) * 2f,
            (Mathf.PerlinNoise(seed + 10f, t) - 0.5f) * 2f,
            (Mathf.PerlinNoise(seed + 20f, t) - 0.5f) * 2f
        ) * shakeMaxAngle * s;

        // لرزش به مرور کم می‌شود
        trauma = Mathf.Max(0f, trauma - shakeDecay * dt);

        // اعمال چرخش و عقب‌رفتن روی آبجکت کامرا شیک (نه روی هدف‌گیری)
        transform.localRotation = baseLocalRot * Quaternion.Euler(currentRot + shakeRot);
        transform.localPosition = baseLocalPos + new Vector3(0f, 0f, -currentBack);
    }
}