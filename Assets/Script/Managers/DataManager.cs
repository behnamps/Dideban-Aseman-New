using System;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

// مدیر داده: تنها نقطه‌ی ذخیره و خواندن سکه، امتیاز، ارتقاها و باز بودن مرحله‌ها
// بقیه‌ی اسکریپت‌ها فقط از این کلاس استفاده می‌کنند
// در آینده برای آنلاین شدن فقط داخل همین کلاس را عوض می‌کنیم
public static class DataManager
{
    // نام کلیدهای ذخیره‌سازی
    private const string GoldKey = "gold";
    private const string LegacyMenuGoldKey = "Gold";
    private static bool legacyGoldMigrationChecked;
    private const string PurchaseRewardPrefix = "purchase_rewarded_";
    private const string ScoreKey = "score";
    private const string UpgradeLevelPrefix = "upgrade_level_";
    private const string LevelUnlockedPrefix = "level_unlocked_";
    private const string HighestUnlockedMissionKey = "highest_unlocked_mission";
    private const string SelectedMissionKey = "selected_mission";
    private const string GiftGivenKey = "first_gift_given";

    // کلیدهای دستاوردها
    private const string BestScoreKey = "best_score";
    private const string TotalKillsKey = "total_kills";
    private const string AchievementClaimedPrefix = "ach_claimed_";

    // کلید داستان
    private const string StoryPurchasedPrefix = "story_purchased_";

    // تعداد سلاح‌های بازی (شماره‌ها از 0 تا 3)
    // اتوکنون 0، هوی‌کنون 1، راکت لانچر 2، هومینگ میسل 3 (مطابق RoundManager)
    public const int WeaponCount = 4;

    // شناسه‌ی ارتقاها (ثابت بمانند و بعد از انتشار تغییر نکنند)
    public const int UpgradeWeapons = 0;   // ارتقای دمیج همه‌ی سلاح‌ها
    public const int UpgradeAmmo = 1;      // ارتقای مهمات پایه‌ی هر دور
    public const int UpgradeBase = 2;      // ارتقای سلامتی پایگاه
    public const int UpgradeCount = 3;

    // سقف ایمنی برای سطح ارتقا (سقف واقعی هر ارتقا در UpgradeData است)
    private const int MaxUpgradeLevel = 999;

    // سقف مقدار، برای جلوگیری از سرریز عدد
    private const int MaxValue = 999999999;

    // رویدادهای تغییر؛ رابط کاربری می‌تواند به آن‌ها گوش بدهد
    public static event Action<int> OnGoldChanged;
    public static event Action<int> OnScoreChanged;
    public static event Action<int> OnLevelUnlocked;
    public static event Action<int, int> OnUpgradeChanged;   // شناسه‌ی ارتقا، سطح جدید
    public static event Action<int> OnKillsChanged;


    // ------------------------------------------------------------
    // سکه
    // ------------------------------------------------------------

    public static int Gold
    {
        get
        {
            MigrateLegacyMenuGold();
            return SecurePrefs.GetInt(GoldKey, 0);
        }
    }

    // موجودی قدیمی MenuGold یک بار به کیف پول اصلی منتقل و کلید قدیمی حذف می‌شود.
    private static void MigrateLegacyMenuGold()
    {
        if (legacyGoldMigrationChecked)
            return;

        legacyGoldMigrationChecked = true;

        if (!SecurePrefs.HasKey(LegacyMenuGoldKey))
            return;

        int currentGold = Mathf.Max(0, SecurePrefs.GetInt(GoldKey, 0));
        int legacyGold = Mathf.Max(0, SecurePrefs.GetInt(LegacyMenuGoldKey, 0));
        int finalGold = (int)Math.Min((long)currentGold + legacyGold, MaxValue);

        SecurePrefs.SetInt(GoldKey, finalGold);
        SecurePrefs.DeleteKey(LegacyMenuGoldKey);
        SecurePrefs.Save();

        if (OnGoldChanged != null)
            OnGoldChanged(finalGold);

        Debug.Log("DataManager: Legacy MenuGold balance migrated to the main gold wallet.");
    }

    // اضافه کردن سکه
    public static void AddGold(int amount)
    {
        if (amount <= 0) return;

        SetGold((long)Gold + amount);
    }

    // خرج کردن سکه؛ اگر کافی نبود false برمی‌گرداند و چیزی کم نمی‌شود
    public static bool TrySpendGold(int amount)
    {
        if (amount <= 0) return false;
        if (Gold < amount) return false;

        SetGold((long)Gold - amount);
        return true;
    }

    // پاداش خرید مصرف‌شدنی را برای هر purchaseToken فقط یک بار ثبت می‌کند.
    // مقدار گلد و نشانگر توکن پیش از یک Save نوشته می‌شوند تا در بازیابی خرید دوباره پاداش ندهیم.
    public static bool AddGoldForPurchaseOnce(string purchaseToken, int amount)
    {
        if (string.IsNullOrEmpty(purchaseToken) || amount < 0)
            return false;

        string rewardKey = PurchaseRewardPrefix + HashPurchaseToken(purchaseToken);

        if (SecurePrefs.GetBool(rewardKey, false))
            return false;

        int finalValue = (int)Math.Max(0, Math.Min((long)Gold + amount, MaxValue));

        SecurePrefs.SetInt(GoldKey, finalValue);
        SecurePrefs.SetBool(rewardKey, true);
        SecurePrefs.Save();

        if (OnGoldChanged != null)
            OnGoldChanged(finalValue);

        return true;
    }

    // توکن خام داخل نام کلید ذخیره نمی‌شود؛ فقط هش ثابت آن استفاده می‌شود.
    private static string HashPurchaseToken(string purchaseToken)
    {
        using (SHA256 sha = SHA256.Create())
        {
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(purchaseToken));
            return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }
    }

    // ذخیره‌ی مقدار نهایی سکه (بین صفر و سقف)
    private static void SetGold(long value)
    {
        int finalValue = (int)Math.Max(0, Math.Min(value, MaxValue));

        SecurePrefs.SetInt(GoldKey, finalValue);
        SecurePrefs.Save();

        if (OnGoldChanged != null)
            OnGoldChanged(finalValue);
    }

    // ------------------------------------------------------------
    // امتیاز
    // ------------------------------------------------------------

    public static int Score
    {
        get { return SecurePrefs.GetInt(ScoreKey, 0); }
    }

    // اضافه کردن امتیاز (بعد از برد)
    public static void AddScore(int amount)
    {
        if (amount <= 0) return;

        SetScore((long)Score + amount);
    }

    // کم کردن امتیاز (بعد از باخت)؛ هیچ‌وقت زیر صفر نمی‌رود
    public static void RemoveScore(int amount)
    {
        if (amount <= 0) return;

        SetScore((long)Score - amount);
    }

    // ذخیره‌ی مقدار نهایی امتیاز (بین صفر و سقف)
    private static void SetScore(long value)
    {
        int finalValue = (int)Math.Max(0, Math.Min(value, MaxValue));

        SecurePrefs.SetInt(ScoreKey, finalValue);

        // اگر امتیاز جدید از بالاترین امتیاز قبلی بیشتر بود، آن را به‌روز کن
        if (finalValue > BestScore)
            SecurePrefs.SetInt(BestScoreKey, finalValue);

        SecurePrefs.Save();

        if (OnScoreChanged != null)
            OnScoreChanged(finalValue);
    }

    // ------------------------------------------------------------
    // ارتقاهای دائمی (فقط سطح هر ارتقا ذخیره می‌شود)
    // قیمت و مقدار هر سطح در UpgradeData حساب می‌شود
    // ------------------------------------------------------------

    // خواندن سطح فعلی یک ارتقا (سطح 0 یعنی هنوز ارتقا نخورده)
    public static int GetUpgradeLevel(int upgradeId)
    {
        if (!IsValidUpgrade(upgradeId)) return 0;

        int level = SecurePrefs.GetInt(UpgradeLevelPrefix + upgradeId, 0);

        return Math.Max(0, Math.Min(level, MaxUpgradeLevel));
    }

    // نوشتن سطح جدید ارتقا (بین صفر و سقف ایمنی)
    // چک کردن سقف واقعی و کم کردن سکه کار صفحه‌ی ارتقاست
    public static void SetUpgradeLevel(int upgradeId, int level)
    {
        if (!IsValidUpgrade(upgradeId)) return;

        int finalLevel = Math.Max(0, Math.Min(level, MaxUpgradeLevel));

        SecurePrefs.SetInt(UpgradeLevelPrefix + upgradeId, finalLevel);
        SecurePrefs.Save();

        if (OnUpgradeChanged != null)
            OnUpgradeChanged(upgradeId, finalLevel);
    }

    // بررسی معتبر بودن شناسه‌ی ارتقا
    private static bool IsValidUpgrade(int upgradeId)
    {
        return upgradeId >= 0 && upgradeId < UpgradeCount;
    }

    // ------------------------------------------------------------
    // پیشرفت مأموریت‌های جدید
    // ------------------------------------------------------------

    // بالاترین شماره مأموریتی که بازیکن اجازه‌ی ورود به آن را دارد.
    // مأموریت اول از ابتدا باز است.
    public static int HighestUnlockedMission
    {
        get { return Mathf.Max(1, SecurePrefs.GetInt(HighestUnlockedMissionKey, 1)); }
    }

    // شماره‌ی مأموریتی که بازیکن برای اجرای فعلی انتخاب کرده است.
    public static int SelectedMission
    {
        get { return Mathf.Max(1, SecurePrefs.GetInt(SelectedMissionKey, 1)); }
    }

    public static void SelectMission(int missionNumber)
    {
        if (missionNumber < 1) return;

        SecurePrefs.SetInt(SelectedMissionKey, missionNumber);
        SecurePrefs.Save();
    }

    // فقط با تمام کردن مأموریتِ مرزی، مأموریت بعدی باز می‌شود.
    // تکرار مأموریت‌های قبلی هرگز پیشرفت را جلو نمی‌برد.
    public static void CompleteMission(int completedMission)
    {
        if (completedMission < 1) return;

        int highestUnlocked = HighestUnlockedMission;

        if (completedMission != highestUnlocked)
            return;

        SecurePrefs.SetInt(HighestUnlockedMissionKey, completedMission + 1);
        SecurePrefs.Save();
    }

    // ------------------------------------------------------------
    // باز بودن مرحله‌ها
    // ------------------------------------------------------------

    // آیا مرحله با خرید (یا شرط دیگر) برای همیشه باز شده است؟
    public static bool IsLevelUnlocked(int levelId)
    {
        if (levelId < 0) return false;

        return SecurePrefs.GetBool(LevelUnlockedPrefix + levelId, false);
    }

    // باز کردن دائمی یک مرحله
    public static void UnlockLevel(int levelId)
    {
        if (levelId < 0) return;
        if (IsLevelUnlocked(levelId)) return;

        SecurePrefs.SetBool(LevelUnlockedPrefix + levelId, true);
        SecurePrefs.Save();

        if (OnLevelUnlocked != null)
            OnLevelUnlocked(levelId);
    }

    // ------------------------------------------------------------
    // هدیه‌ی بار اول
    // ------------------------------------------------------------

    // آیا هدیه‌ی بار اول قبلاً داده شده؟
    public static bool IsFirstGiftGiven()
    {
        return SecurePrefs.GetBool(GiftGivenKey, false);
    }

    // ثبت اینکه هدیه داده شد (فقط FirstTimeGift صدا می‌زند)
    public static void MarkFirstGiftGiven()
    {
        SecurePrefs.SetBool(GiftGivenKey, true);
        SecurePrefs.Save();
    }

    // ------------------------------------------------------------
    // دستاوردها
    // ------------------------------------------------------------

    // بالاترین امتیازی که بازیکن تا امروز گرفته
    // اگر بازیکن قبل از این آپدیت امتیاز داشته، همان امتیاز فعلی هم حساب می‌شود
    public static int BestScore
    {
        get { return Math.Max(SecurePrefs.GetInt(BestScoreKey, 0), Score); }
    }

    // مجموع دشمن‌های کشته‌شده در کل بازی
    public static int TotalKills
    {
        get { return SecurePrefs.GetInt(TotalKillsKey, 0); }
    }

    // اضافه کردن به تعداد کل کشته‌ها (بعد از پایان مرحله یا هر بار کشتن)
    public static void AddKills(int amount)
    {
        if (amount <= 0) return;

        long newValue = (long)TotalKills + amount;
        int finalValue = (int)Math.Min(newValue, MaxValue);

        SecurePrefs.SetInt(TotalKillsKey, finalValue);
        SecurePrefs.Save();

        if (OnKillsChanged != null)
            OnKillsChanged(finalValue);
    }

    // آیا جایزه‌ی این دستاورد قبلاً گرفته شده؟
    public static bool IsAchievementClaimed(string achievementId)
    {
        if (string.IsNullOrEmpty(achievementId)) return false;

        return SecurePrefs.GetBool(AchievementClaimedPrefix + achievementId, false);
    }

    // ثبت اینکه جایزه‌ی این دستاورد گرفته شد
    public static void MarkAchievementClaimed(string achievementId)
    {
        if (string.IsNullOrEmpty(achievementId)) return;

        SecurePrefs.SetBool(AchievementClaimedPrefix + achievementId, true);
        SecurePrefs.Save();
    }

    // ------------------------------------------------------------
    // داستان (پرونده‌ها)
    // ------------------------------------------------------------

    // آیا داستان (پرونده) قبلاً خریداری شده است؟
    public static bool IsStoryPurchased(string storyId)
    {
        if (string.IsNullOrEmpty(storyId)) return false;

        return SecurePrefs.GetBool(StoryPurchasedPrefix + storyId, false);
    }

    // ثبت خرید پرونده
    public static void MarkStoryPurchased(string storyId)
    {
        if (string.IsNullOrEmpty(storyId)) return;
        if (IsStoryPurchased(storyId)) return;

        SecurePrefs.SetBool(StoryPurchasedPrefix + storyId, true);
        SecurePrefs.Save();
    }
}