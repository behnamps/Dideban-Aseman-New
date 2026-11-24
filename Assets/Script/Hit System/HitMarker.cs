using UnityEngine;
using UnityEngine.UI;

// هیت مارکر: چهار خط مورب دور مرکز کراس‌هیر که با ضربه به دشمن ظاهر می‌شود
// ضربه‌ی عادی: سفید و کوتاه. کشتن: قرمز، بزرگ‌تر و طولانی‌تر
// این اسکریپت را روی یک آبجکت خالی زیر Canvas بگذار (کنار کراس‌هیر، نه داخل آن)
public class HitMarker : MonoBehaviour
{
    // دسترسی راحت از Enemy (HitMarker.Show)
    public static HitMarker Instance { get; private set; }

    [Header("شکل (به واحد Canvas)")]
    // طول هر خط
    public float barLength = 18f;
    // ضخامت هر خط
    public float barThickness = 4f;
    // فاصله‌ی شروع خط‌ها از مرکز (باید بیشتر از بازترین حالت کراس‌هیر باشد)
    public float gap = 14f;

    [Header("رنگ")]
    public Color hitColor = Color.white;
    public Color killColor = new Color(1f, 0.15f, 0.1f, 1f);

    [Header("زمان (ثانیه)")]
    public float hitDuration = 0.15f;
    public float killDuration = 0.35f;

    [Header("پاپ اولیه (ضریب بزرگی در لحظه‌ی شروع)")]
    public float hitPop = 1.3f;
    public float killPop = 1.6f;

    private RectTransform root;
    private CanvasGroup group;
    private readonly Image[] bars = new Image[4];

    private float timer;
    private float duration;
    private float pop;
    private bool isKill;
    private bool showing;
    // رنگ فعلی خط‌ها کشتن است یا نه (برای اینکه بی‌دلیل رنگ را عوض نکنیم)
    private bool colorIsKill;

    private void Awake()
    {
        Instance = this;

        root = transform as RectTransform;

        // برای محو شدن سبک (بدون بازسازی گرافیک UI)
        group = GetComponent<CanvasGroup>();
        if (group == null)
            group = gameObject.AddComponent<CanvasGroup>();

        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        BuildBars();

        // تا وقتی ضربه‌ای نیامده Update اجرا نشود
        enabled = false;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // ساختن چهار خط مورب با کد
    private void BuildBars()
    {
        for (int i = 0; i < 4; i++)
        {
            GameObject go = new GameObject("Bar" + i, typeof(RectTransform));
            go.transform.SetParent(transform, false);

            Image img = go.AddComponent<Image>();
            img.color = hitColor;
            // خط‌ها نباید لمس را بگیرند
            img.raycastTarget = false;

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(barLength, barThickness);

            // زاویه‌ها: ۴۵، ۱۳۵، ۲۲۵، ۳۱۵ درجه
            float angle = 45f + 90f * i;
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));

            // خط طوری می‌چرخد که طولش به سمت مرکز باشد
            rt.anchoredPosition = dir * (gap + barLength * 0.5f);
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);

            bars[i] = img;
        }

        colorIsKill = false;
    }

    // این تابع را Enemy صدا می‌زند: kill = true یعنی دشمن مرد
    public static void Show(bool kill)
    {
        if (Instance != null)
            Instance.ShowInternal(kill);
    }

    private void ShowInternal(bool kill)
    {
        // اگر ضربدر قرمز هنوز نمایش داده می‌شود، با ضربه‌ی عادی پاک نشود
        if (showing && isKill && !kill)
            return;

        isKill = kill;
        duration = kill ? killDuration : hitDuration;
        pop = kill ? killPop : hitPop;

        SetColor(kill);

        timer = 0f;
        showing = true;
        enabled = true;
    }

    // رنگ خط‌ها فقط وقتی عوض می‌شود که لازم باشد
    private void SetColor(bool kill)
    {
        if (colorIsKill == kill)
            return;

        Color c = kill ? killColor : hitColor;

        for (int i = 0; i < bars.Length; i++)
            bars[i].color = c;

        colorIsKill = kill;
    }

    private void Update()
    {
        timer += Time.unscaledDeltaTime;

        float t = timer / Mathf.Max(0.01f, duration);

        // پایان نمایش
        if (t >= 1f)
        {
            group.alpha = 0f;
            root.localScale = Vector3.one;
            showing = false;
            enabled = false;
            return;
        }

        // پاپ: در ۲۵ درصد اول از بزرگ به اندازه‌ی عادی برمی‌گردد
        float s = Mathf.Lerp(pop, 1f, Mathf.Clamp01(t / 0.25f));
        root.localScale = Vector3.one * s;

        // ۴۰ درصد اول کامل دیده می‌شود، بعد محو می‌شود
        group.alpha = t < 0.4f ? 1f : 1f - (t - 0.4f) / 0.6f;
    }
}