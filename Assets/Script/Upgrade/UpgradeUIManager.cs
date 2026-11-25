using TMPro;
using UnityEngine;
using UnityEngine.UI;

// مدیر یک کارت ارتقا (دمیج سلاح‌ها، مهمات یا سلامتی پایگاه)
// همین اسکریپت روی هر سه کارت گذاشته می‌شود
// فقط UpgradeData هر کارت فرق می‌کند
// کل کارت یک دکمه است؛ با کلیک سکه کم می‌شود و سطح بالا می‌رود
public class UpgradeUIManager : MonoBehaviour
{
    [Header("اطلاعات این ارتقا")]
    public UpgradeData data;

    [Header("کل کارت (دکمه)")]
    public Button cardButton;

    [Header("متن‌های روی کادرهای خالی")]
    public TMP_Text currentLevelText;   // کادر «سطح فعلی»
    public TMP_Text nextLevelText;      // کادر «سطح بعدی»
    public TMP_Text costText;           // کادر «هزینه‌ی ارتقا»

    [Header("فروشگاه سکه (اختیاری)")]
    public GameObject shopPanel;        // وقتی سکه کم بود باز می‌شود

    private void Awake()
    {
        // دکمه فقط یک بار وصل می‌شود
        if (cardButton != null)
            cardButton.onClick.AddListener(OnCardClicked);
    }

    private void OnEnable()
    {
        // هر بار که کارت نمایش داده می‌شود، متن‌ها به‌روز می‌شوند
        DataManager.OnUpgradeChanged += OnUpgradeChanged;
        Refresh();
    }

    private void OnDisable()
    {
        DataManager.OnUpgradeChanged -= OnUpgradeChanged;
    }

    // ------------------------------------------------------------
    // نمایش سطح فعلی، سطح بعدی و هزینه
    // ------------------------------------------------------------
    private void Refresh()
    {
        if (data == null) return;

        int level = DataManager.GetUpgradeLevel(data.upgradeId);

        if (currentLevelText != null)
            currentLevelText.text = level.ToString();

        if (data.IsMaxLevel(level))
        {
            // آخرین سطح: دیگر ارتقایی نمانده
            if (nextLevelText != null) nextLevelText.text = "حداکثر";
            if (costText != null) costText.text = "-";
        }
        else
        {
            if (nextLevelText != null) nextLevelText.text = (level + 1).ToString();
            if (costText != null) costText.text = data.GetPrice(level).ToString();
        }
    }

    // ------------------------------------------------------------
    // کلیک روی کارت
    // ------------------------------------------------------------
    private void OnCardClicked()
    {
        if (data == null) return;

        int level = DataManager.GetUpgradeLevel(data.upgradeId);

        // در آخرین سطح هیچ اتفاقی نمی‌افتد
        if (data.IsMaxLevel(level)) return;

        int price = data.GetPrice(level);

        // اگر سکه کافی نباشد، چیزی کم نمی‌شود و فروشگاه باز می‌شود
        if (price > 0 && !DataManager.TrySpendGold(price))
        {
            if (shopPanel != null) shopPanel.SetActive(true);
            return;
        }

        // سکه کم شد (یا قیمت صفر بود): سطح یکی بالا می‌رود
        DataManager.SetUpgradeLevel(data.upgradeId, level + 1);
    }

    // وقتی سطح همین ارتقا عوض شد، متن‌ها به‌روز می‌شوند
    private void OnUpgradeChanged(int upgradeId, int newLevel)
    {
        if (data == null) return;
        if (upgradeId != data.upgradeId) return;

        Refresh();
    }
}