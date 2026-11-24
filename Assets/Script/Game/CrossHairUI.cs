using UnityEngine;

public class CrossHairUI : MonoBehaviour
{
    // دسترسی سراسری، چون در صحنه فقط یک کراس‌هیر داریم
    public static CrossHairUI Instance { get; private set; }

    public RectTransform crossHair;

    [Header("Sizes")]
    [SerializeField] private float minSize = 70f;   // حالت بسته
    [SerializeField] private float maxSize = 200f;  // حالت کاملاً باز

    [Header("Speeds")]
    [SerializeField] private float recoverSpeed = 0.1f; // سرعت برگشت spread به صفر (در ثانیه)
    [SerializeField] private float sizeLerpSpeed = 5f; // نرمی تغییر سایز

    private float spread;       // مقدار بین 0 تا 1
    private float currentSize;

    private void Awake()
    {
        // ساخت سینگلتون ساده
        Instance = this;
        currentSize = minSize;
    }

    /// <summary>
    /// هر سلاح بعد از شلیک این تابع رو صدا می‌زنه.
    /// amount مثلاً 0.1 یعنی 10 درصد باز شدن
    /// </summary>
    public void Kick(float amount)
    {
        // جمع شدن شلیک سلاح‌های هم‌زمان، با سقف 1
        spread = Mathf.Clamp01(spread + amount);
    }

    private void Update()
    {
        // برگشت تدریجی به حالت بسته
        spread = Mathf.MoveTowards(spread, 0f, recoverSpeed * Time.deltaTime);

        // تبدیل درصد به سایز واقعی
        float targetSize = Mathf.Lerp(minSize, maxSize, spread);

        // حرکت نرم به سمت سایز هدف
        currentSize = Mathf.Lerp(currentSize, targetSize, sizeLerpSpeed * Time.deltaTime);

        crossHair.sizeDelta = new Vector2(currentSize, currentSize);
    }
}