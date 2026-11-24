using System;
using UnityEngine;

// مدیر داده: تنها نقطه‌ی ذخیره و خواندن سکه، امتیاز، مهمات و باز بودن مرحله‌ها
// بقیه‌ی اسکریپت‌ها فقط از این کلاس استفاده می‌کنند
// در آینده برای آنلاین شدن فقط داخل همین کلاس را عوض می‌کنیم
public static class DataManager
{
    // نام کلیدهای ذخیره‌سازی
    private const string GoldKey = "gold";
    private const string ScoreKey = "score";
    private const string AmmoKeyPrefix = "ammo_";
    private const string LevelUnlockedPrefix = "level_unlocked_";
    private const string GiftGivenKey = "first_gift_given";

    // کلیدهای دستاوردها
    private const string BestScoreKey = "best_score";
    private const string TotalKillsKey = "total_kills";
    private const string AchievementClaimedPrefix = "ach_claimed_";

    // کلید داستان
    private const string StoryPurchasedPrefix = "story_purchased_";

    // تعداد سلاح‌های بازی (شماره‌ها از 0 تا 3)
    // تیربار 0، راکت 1، رهگیر 2، توپ 40 میلی‌متری 3
    public const int WeaponCount = 4;

    // سقف مقدار، برای جلوگیری از سرریز عدد
    private const int MaxValue = 999999999;

    // رویدادهای تغییر؛ رابط کاربری می‌تواند به آن‌ها گوش بدهد
    public static event Action<int> OnGoldChanged;
    public static event Action<int> OnScoreChanged;
    public static event Action<int> OnLevelUnlocked;
    public static event Action<int, int> OnAmmoChanged;   // شماره‌ی سلاح، مقدار جدید
    public static event Action<int> OnKillsChanged;


    // ------------------------------------------------------------
    // سکه
    // ------------------------------------------------------------

    public static int Gold
    {
        get { return SecurePrefs.GetInt(GoldKey, 0); }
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
    // مهمات خریداری‌شده (برای هر سلاح جدا)
    // ------------------------------------------------------------

    // خواندن مهمات ذخیره‌شده‌ی یک سلاح
    public static int GetAmmo(int weaponId)
    {
        if (!IsValidWeapon(weaponId)) return 0;

        return SecurePrefs.GetInt(AmmoKeyPrefix + weaponId, 0);
    }

    // اضافه کردن مهمات به یک سلاح (بعد از خرید یا هدیه)
    public static void AddAmmo(int weaponId, int amount)
    {
        if (!IsValidWeapon(weaponId)) return;
        if (amount <= 0) return;

        SetAmmo(weaponId, (long)GetAmmo(weaponId) + amount);
    }

    // مصرف مهمات؛ اگر کافی نبود false برمی‌گرداند
    public static bool TrySpendAmmo(int weaponId, int amount)
    {
        if (!IsValidWeapon(weaponId)) return false;
        if (amount <= 0) return false;
        if (GetAmmo(weaponId) < amount) return false;

        SetAmmo(weaponId, (long)GetAmmo(weaponId) - amount);
        return true;
    }

    // نوشتن مستقیم مقدار مهمات (برای ذخیره‌ی باقی‌مانده‌ی آخر دور)
    public static void SetAmmoDirect(int weaponId, int value)
    {
        if (!IsValidWeapon(weaponId)) return;

        SetAmmo(weaponId, value);
    }

    // ذخیره‌ی مقدار نهایی مهمات (بین صفر و سقف)
    private static void SetAmmo(int weaponId, long value)
    {
        int finalValue = (int)Math.Max(0, Math.Min(value, MaxValue));

        SecurePrefs.SetInt(AmmoKeyPrefix + weaponId, finalValue);
        SecurePrefs.Save();

        if (OnAmmoChanged != null)
            OnAmmoChanged(weaponId, finalValue);
    }

    // بررسی معتبر بودن شماره‌ی سلاح
    private static bool IsValidWeapon(int weaponId)
    {
        return weaponId >= 0 && weaponId < WeaponCount;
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

    // ثبت اینکه هدیه داده شد (فقط GiftManager صدا می‌زند)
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

    // آیا داستان قبلاً خریداری شده است؟
    // بررسی خریداری شدن پرونده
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