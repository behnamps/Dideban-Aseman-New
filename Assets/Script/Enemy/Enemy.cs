using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Enemy : MonoBehaviour
{
    public EnemyType enemyType;

    [Space(10)]
    public float maxHp;      // جون کامل (از NewLoader خونده می‌شه)
    public float hp;         // جون فعلی
    public float damage;     // دمیجی که این دشمن می‌زنه
    public int goldReward;

    [Space(10)]
    public Image healthBar;  // نوار سلامت بالای سر دشمن


    [Header("Pool Keys")]
    // کلید پارتیکل انفجار توی PM
    [SerializeField] private string explosionPoolKey = "explosion";
    // کلید مدل نابودشده‌ی همین دشمن توی PM (مثلاً برای تانک ۱)
    [SerializeField] private string wreckPoolKey = "tank1-destroyed";

    [Header("Sound Effects")]
    public AudioClip exploEffect;
    public AudioSource audioSource;

    // true یعنی دشمن زنده‌ست. با مرگ false می‌شه تا Die دو بار اجرا نشه
    public bool deadEnemy = true;

    [Space(10)]
    public GameObject rewardUI;

    // واکنش به ضربه (فلش، پالس و تکون). اگر روی دشمن نبود، بدون واکنش کار می‌کند
    private HitReaction hitReaction;

    private void Awake()
    {
        hitReaction = GetComponent<HitReaction>();
    }

    // هر بار که دشمن از پول بیرون میاد و روشن می‌شه اجرا می‌شه
    // چون Start فقط یک بار اجرا می‌شه، ریست‌ها باید اینجا باشن
    private void OnEnable()
    {
        // ثبت دشمن توی لیست مشترک (برای موشک‌های هدایت‌شونده)
        EnemyRegistry.Add(this);

        // ریست وضعیت برای «تولد دوباره»
        deadEnemy = true;
        hp = maxHp;
        UpdateHealthBar();

        // خوندن مقدارها از NewLoader (با تأخیر نیم‌ثانیه مثل قبل)
        StartCoroutine(InstansValues());
    }

    // هر بار که دشمن خاموش می‌شه (مرگ) از لیست مشترک حذف می‌شه
    private void OnDisable()
    {
        EnemyRegistry.Remove(this);
    }

    IEnumerator InstansValues()
    {
        yield return new WaitForSeconds(0.5f);

        if (NewLoader.i == null)
        {
            Debug.LogError("Enemy: NewLoader is missing from this scene.", this);
            yield break;
        }

        EnemyProfile data = NewLoader.i.GetData(enemyType);
        if (data == null) yield break;

        maxHp = data.health;
        damage = data.damage;
        goldReward = data.goldReward;

        hp = maxHp;
        UpdateHealthBar();
    }

    private void Update()
    {
        // نوار سلامت همیشه به سمت درون بچرخه
        if (healthBar == null || Refs.I.Drone == null)
            return;

        healthBar.transform.LookAt(Refs.I.Drone);
    }

    // hitStrength: ۱ برای گلوله‌ی معمولی. اگر خواستی انفجار قوی‌تر حس بشه، در راکت و موشک ۲ بده
    // سلاح‌هایی که فقط مقدار دمیج می‌دهند بدون تغییر کار می‌کنند
    public void TakeDamage(float amount, float hitStrength = 1f)
    {
        // دشمنی که مرده دیگه دمیج نمی‌گیره
        if (!deadEnemy)
            return;

        hp -= amount;
        UpdateHealthBar();

        if (hp <= 0f)
        {
            // ضربدر قرمز: دشمن کشته شد
            HitMarker.Show(true);

            Die();

            if (RoundManager.Instance != null)
                RoundManager.Instance.CheckAmmoFailure();

            return;
        }

        // ضربدر سفید: ضربه خورد ولی زنده است
        HitMarker.Show(false);

        // دشمن هنوز زنده است، پس واکنش ضربه نشان بده
        if (hitReaction != null)
            hitReaction.OnHit(hitStrength);

        if (RoundManager.Instance != null)
            RoundManager.Instance.CheckAmmoFailure();
    }

    // پر کردن نوار سلامت بر اساس جون فعلی
    private void UpdateHealthBar()
    {
        if (healthBar == null)
            return;

        healthBar.fillAmount = maxHp > 0f ? Mathf.Clamp01(hp / maxHp) : 1f;
    }

    public float Map(float value, float inMin, float inMax, float outMin, float outMax)
    {
        return (value - inMin) * (outMax - outMin) / (inMax - inMin) + outMin;
    }

    public void Die()
    {
        // برای اینکه یک بار اجرا بشه نه 2 بار
        if (!deadEnemy)
            return;

        deadEnemy = false;

        DroneAudio.instance.Explosion1Sound();

        // ثبت تعداد کشتار و سکه‌ی این دشمن پیش از بررسی دشمن آخر
        if (RoundManager.Instance != null)
            RoundManager.Instance.AddKill(goldReward);

        // چک کردن اینکه تمام دشمنان از بین رفتند (MissionManager وقتی صفر شد برد می‌ده)
        MissionManager.instance.OneEnemyDown();

        ShowRewardPopUp();

        if (PM.instance != null)
        {
            // پارتیکل انفجار از پول
            if (!string.IsNullOrEmpty(explosionPoolKey))
                EnemyPM.instance.Get(explosionPoolKey, transform.position, transform.rotation);

            // مدل نابودشده از پول (با AutoDisable بعد از چند ثانیه خاموش می‌شه)
            if (!string.IsNullOrEmpty(wreckPoolKey))
                EnemyPM.instance.Get(wreckPoolKey, transform.position, transform.rotation);
        }

        // به‌جای Destroy، دشمن خاموش می‌شه و به پول برمی‌گرده
        gameObject.SetActive(false);
    }


    void ShowRewardPopUp()
    {
        GameObject myTextGameObject = Instantiate(rewardUI, Refs.I.MainCanvas.transform, false);

        myTextGameObject.GetComponent<Text>().text = " + " + goldReward.ToString();

        myTextGameObject.SetActive(true);

        RectTransform rect = myTextGameObject.GetComponent<RectTransform>();

        Vector3 screenPos = Camera.main.WorldToScreenPoint(transform.position);

        RectTransform canvasRect = Refs.I.MainCanvas.transform as RectTransform;

        Camera uiCamera = Refs.I.MainCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : Refs.I.MainCanvas.worldCamera;

        if (screenPos.z > 0 &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect,
                screenPos,
                uiCamera,
                out Vector2 localPos))
        {
            rect.anchoredPosition = localPos;
        }
    }
}