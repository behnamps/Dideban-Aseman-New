using UnityEngine;

// واکنش ساده‌ی دشمن به ضربه: روشن شدن رنگ، پالس اندازه، تکون خیلی کم و صدا
// این اسکریپت را روی همان آبجکتی بگذار که Enemy روی آن است (ریشه‌ی دشمن)
// شرط کار کردن فلش: شیدر متریال‌های دشمن Legacy Shaders/Diffuse باشد
public class HitReaction : MonoBehaviour
{
    [Header("مدل ظاهری (اگر خالی بود خودکار پیدا می‌شود)")]
    public Transform visualRoot;

    [Header("فلش (روشن شدن رنگ)")]
    // رنگ متریال در لحظه‌ی ضربه چند برابر شود (۱ یعنی بدون فلش، ۱.۸ پیش‌فرض)
    public float flashIntensity = 1.8f;
    // مدت فلش به ثانیه
    public float flashDuration = 0.03f;

    [Header("پالس و تکون")]
    // چند درصد مدل بزرگ شود (۰.۰۷ یعنی ۷ درصد)
    public float pulseScale = 0.07f;
    // مدت پالس و تکون به ثانیه
    public float pulseDuration = 0.08f;
    // مقدار تکون به متر (در فضای محلی مدل)
    public float shakeDistance = 0.15f;

    [Header("محدودیت برای تیربار")]
    // کمترین فاصله‌ی بین دو واکنش (فلش، پالس و صدا با هم)
    public float minHitInterval = 0.12f;

    [Header("صدا (اختیاری)")]
    // اگر خالی بود از Enemy یا خود آبجکت گرفته می‌شود
    public AudioSource audioSource;
    // یک یا چند صدای برخورد؛ اگر خالی باشد صدایی پخش نمی‌شود
    public AudioClip[] hitClips;
    [Range(0f, 1f)] public float volume = 0.7f;
    // تغییر تصادفی زیر و بمی تا صدا تکراری حس نشود
    public float pitchMin = 0.9f;
    public float pitchMax = 1.1f;

    // شناسه‌ی پراپرتی رنگ در شیدر (یک بار حساب می‌شود)
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    // فقط مش‌ها فلش می‌خورند (پارتیکل و UI نه)
    private Renderer[] renderers;
    // رنگ اصلی هر اسلات متریال هر Renderer
    private Color[][] baseColors;
    // آیا این اسلات پراپرتی رنگ دارد
    private bool[][] hasColor;

    // یک بلوک مشترک که هر بار پر و روی یک اسلات اعمال می‌شود
    private MaterialPropertyBlock block;

    // وضعیت اولیه‌ی مدل برای برگشت بعد از پالس
    private Vector3 baseScale;
    private Vector3 basePosition;

    private bool active;
    private bool flashing;
    private float timer;
    private float strength = 1f;
    private Vector3 shakeDirection;
    private float nextHitTime;

    private void Awake()
    {
        block = new MaterialPropertyBlock();

        // پیدا کردن مدل ظاهری اگر دستی وصل نشده
        if (visualRoot == null)
            visualRoot = FindVisualRoot();

        if (visualRoot != null)
        {
            baseScale = visualRoot.localScale;
            basePosition = visualRoot.localPosition;
        }

        if (audioSource == null)
        {
            Enemy enemy = GetComponent<Enemy>();
            if (enemy != null) audioSource = enemy.audioSource;
        }

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        CacheRenderers();
    }

    // اولین فرزندی که مش دارد را به‌عنوان مدل انتخاب می‌کند
    private Transform FindVisualRoot()
    {
        foreach (Transform child in transform)
        {
            if (child.GetComponentInChildren<MeshRenderer>(true) != null ||
                child.GetComponentInChildren<SkinnedMeshRenderer>(true) != null)
                return child;
        }

        return null;
    }

    // یک بار در شروع: رنگ اصلی همه‌ی اسلات‌های متریال را ذخیره می‌کنیم
    private void CacheRenderers()
    {
        Transform searchRoot = visualRoot != null ? visualRoot : transform;
        Renderer[] all = searchRoot.GetComponentsInChildren<Renderer>(true);

        int count = 0;
        foreach (Renderer r in all)
            if (r is MeshRenderer || r is SkinnedMeshRenderer) count++;

        renderers = new Renderer[count];
        baseColors = new Color[count][];
        hasColor = new bool[count][];

        int index = 0;
        foreach (Renderer r in all)
        {
            if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer))
                continue;

            Material[] mats = r.sharedMaterials;
            baseColors[index] = new Color[mats.Length];
            hasColor[index] = new bool[mats.Length];

            for (int i = 0; i < mats.Length; i++)
            {
                // اگر متریال یا پراپرتی رنگ نداشت، این اسلات فلش نمی‌خورد
                if (mats[i] != null && mats[i].HasProperty(ColorId))
                {
                    baseColors[index][i] = mats[i].GetColor(ColorId);
                    hasColor[index][i] = true;
                }
            }

            renderers[index] = r;
            index++;
        }
    }

    // هر بار که دشمن از Pool بیرون می‌آید، همه‌چیز ریست می‌شود
    private void OnEnable()
    {
        ResetAll();
    }

    // اگر وسط واکنش دشمن خاموش شد، همه‌چیز به حالت اول برگردد
    private void OnDisable()
    {
        ResetAll();
    }

    // Enemy بعد از کم کردن جون (در صورت زنده ماندن) این تابع را صدا می‌زند
    // hitStrength: ۱ یعنی ضربه‌ی معمولی، ۲ یعنی دو برابر قوی‌تر (مثلاً انفجار)
    public void OnHit(float hitStrength = 1f)
    {
        // جلوگیری از چشمک زدن مداوم با تیربار
        if (Time.time < nextHitTime)
            return;

        nextHitTime = Time.time + minHitInterval;
        strength = hitStrength;

        StartFlash();
        StartPulse();
        PlaySound();
    }

    // روشن کردن رنگ همه‌ی اسلات‌ها (ضرب رنگ اصلی در شدت فلش)
    private void StartFlash()
    {
        if (renderers == null)
            return;

        float k = 1f + (flashIntensity - 1f) * strength;

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
                continue;

            for (int s = 0; s < baseColors[i].Length; s++)
            {
                if (!hasColor[i][s])
                    continue;

                Color c = baseColors[i][s];
                block.SetColor(ColorId, new Color(c.r * k, c.g * k, c.b * k, c.a));
                renderers[i].SetPropertyBlock(block, s);
            }
        }

        flashing = true;
    }

    // برگرداندن رنگ‌های اصلی (پاک کردن بلوک هر اسلات)
    private void RestoreColors()
    {
        if (!flashing || renderers == null)
            return;

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
                continue;

            for (int s = 0; s < baseColors[i].Length; s++)
            {
                if (hasColor[i][s])
                    renderers[i].SetPropertyBlock(null, s);
            }
        }

        flashing = false;
    }

    private void StartPulse()
    {
        // اگر ضربه‌ی قبلی هنوز تمام نشده، از اول شروع می‌شود (روی هم جمع نمی‌شود)
        timer = 0f;
        active = true;

        // جهت تکون تصادفی و افقی
        Vector2 dir = Random.insideUnitCircle.normalized;
        shakeDirection = new Vector3(dir.x, 0f, dir.y);
    }

    private void PlaySound()
    {
        if (audioSource == null || hitClips == null || hitClips.Length == 0)
            return;

        AudioClip clip = hitClips[Random.Range(0, hitClips.Length)];

        if (clip == null)
            return;

        audioSource.pitch = Random.Range(pitchMin, pitchMax);
        audioSource.PlayOneShot(clip, volume);
    }

    private void Update()
    {
        if (!active)
            return;

        timer += Time.deltaTime;

        // پایان فلش
        if (flashing && timer >= flashDuration)
            RestoreColors();

        // پالس و تکون: ۰ ← ۱ ← ۰ در طول مدت پالس
        if (visualRoot != null)
        {
            float p = Mathf.Clamp01(timer / Mathf.Max(0.01f, pulseDuration));
            float curve = Mathf.Sin(p * Mathf.PI);

            visualRoot.localScale = baseScale * (1f + pulseScale * strength * curve);
            visualRoot.localPosition = basePosition + shakeDirection * shakeDistance * strength * curve;
        }

        // پایان کل واکنش
        if (timer >= Mathf.Max(flashDuration, pulseDuration))
            ResetAll();
    }

    // برگرداندن همه‌چیز به حالت اول
    private void ResetAll()
    {
        RestoreColors();

        if (visualRoot != null)
        {
            visualRoot.localScale = baseScale;
            visualRoot.localPosition = basePosition;
        }

        active = false;
        timer = 0f;
    }
}