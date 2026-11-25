using System;
using UnityEngine;

// اطلاعات یک ارتقا (دمیج سلاح‌ها، مهمات یا سلامتی پایگاه)
// از منوی Create > Game > Upgrade Data ساخته می‌شود
// قیمت و مقدار هر سطح با فرمول حساب می‌شود و جدول دستی لازم نیست
//
// برای آپدیت‌های بعدی فقط maxLevel را بالا ببر
// بعد از انتشار basePrice و priceGrowth و valuePerLevel را تغییر نده
[CreateAssetMenu(fileName = "Upgrade_", menuName = "Game/Upgrade Data")]
public class UpgradeData : ScriptableObject
{
    // بیشترین قیمتی که فرمول می‌تواند بدهد (برای جلوگیری از سرریز)
    private const int MaxPrice = 999999999;

    [Header("شناسه (باید با DataManager یکی باشد)")]
    [Tooltip("0 دمیج سلاح‌ها، 1 مهمات، 2 سلامتی پایگاه")]
    public int upgradeId;

    [Header("نمایش")]
    public string title;                // اسم ارتقا (مثلاً ارتقای آسیب سلاح)

    [Header("سقف سطح")]
    public int maxLevel = 5;            // حداکثر سطح (در آپدیت بعدی بالا ببر)

    [Header("قیمت (قیمت سطح بعد = پایه × ضریب رشد ^ سطح فعلی)")]
    public int basePrice = 100;         // قیمت رفتن از سطح 0 به سطح 1
    public float priceGrowth = 1.25f;   // ضریب رشد قیمت (بین 1.15 تا 1.3 معمولاً خوب است)

    [Header("اثر (مقدار سطح = مقدار پایه + افزایش هر سطح × سطح)")]
    [Tooltip("برای دمیج و مهمات ضریب است (1 یعنی بدون تغییر). برای پایگاه همان HP پایه")]
    public float baseValue = 1f;        // مقدار در سطح 0
    public float valuePerLevel = 0.1f;  // افزایش مقدار با هر سطح

    // ------------------------------------------------------------
    // توابع محاسبه (فقط می‌خوانند و چیزی را تغییر نمی‌دهند)
    // ------------------------------------------------------------

    // آیا این سطح، آخرین سطح است؟
    public bool IsMaxLevel(int currentLevel)
    {
        return currentLevel >= maxLevel;
    }

    // قیمت رفتن از سطح فعلی به سطح بعد
    public int GetPrice(int currentLevel)
    {
        if (currentLevel < 0) currentLevel = 0;

        // با double حساب می‌کنیم که سطح‌های بالا سرریز نکنند
        double price = basePrice * Math.Pow(priceGrowth, currentLevel);

        if (price > MaxPrice) return MaxPrice;
        if (price < 0) return 0;

        return (int)Math.Round(price);
    }

    // مقدار اثر در یک سطح (برای نمایش یا اعمال در بازی)
    public float GetValue(int level)
    {
        if (level < 0) level = 0;
        if (level > maxLevel) level = maxLevel;

        return baseValue + valuePerLevel * level;
    }

    // ------------------------------------------------------------
    // جلوگیری از عددهای اشتباه در Inspector
    // ------------------------------------------------------------
    private void OnValidate()
    {
        if (upgradeId < 0) upgradeId = 0;
        if (upgradeId >= DataManager.UpgradeCount)
            upgradeId = DataManager.UpgradeCount - 1;

        if (maxLevel < 1) maxLevel = 1;
        if (basePrice < 0) basePrice = 0;
        if (priceGrowth < 1f) priceGrowth = 1f;
        if (valuePerLevel < 0f) valuePerLevel = 0f;
    }
}