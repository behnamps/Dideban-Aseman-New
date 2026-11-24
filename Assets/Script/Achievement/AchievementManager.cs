using System.Collections.Generic;
using UnityEngine;

// مدیر اصلی دستاوردها
// ساخت کارت‌ها، بررسی پیشرفت و پرداخت جایزه
public class AchievementManager : MonoBehaviour
{
    [Header("تنظیمات کارت‌ها")]
    public AchievementCard achievementPrefab;
    public Transform contentParent;

    [Header("لیست دستاوردها")]
    public AchievementData[] achievements;

    private List<AchievementCard> cards = new List<AchievementCard>();
    private List<AchievementData> activeAchievements = new List<AchievementData>();

    private bool isInitialized;

    // هنگام فعال شدن پنل دستاوردها
    private void OnEnable()
    {
        DataManager.OnScoreChanged += OnProgressChanged;
        DataManager.OnKillsChanged += OnProgressChanged;

        InitializeAchievements();
        RefreshAchievements();
    }

    // قطع اتصال رویدادها
    private void OnDisable()
    {
        DataManager.OnScoreChanged -= OnProgressChanged;
        DataManager.OnKillsChanged -= OnProgressChanged;
    }

    // ساخت کارت‌ها فقط یک بار انجام می‌شود
    private void InitializeAchievements()
    {
        if (isInitialized) return;

        if (achievementPrefab == null || contentParent == null)
        {
            Debug.LogError("AchievementManager: Prefab یا Content Parent تنظیم نشده است.");
            return;
        }

        isInitialized = true;

        if (achievements == null) return;

        HashSet<string> usedIds = new HashSet<string>();

        foreach (AchievementData data in achievements)
        {
            if (data == null || string.IsNullOrWhiteSpace(data.id))
            {
                Debug.LogWarning("AchievementManager: یک دستاورد فاقد شناسه معتبر است.");
                continue;
            }

            if (!usedIds.Add(data.id))
            {
                Debug.LogWarning("AchievementManager: شناسه تکراری " + data.id);
                continue;
            }

            AchievementCard card = Instantiate(
                achievementPrefab,
                contentParent,
                false
            );

            card.Setup(data, ClaimAchievement);

            cards.Add(card);
            activeAchievements.Add(data);
        }
    }

    // تغییر امتیاز یا تعداد کشته‌ها
    private void OnProgressChanged(int value)
    {
        RefreshAchievements();
    }

    // به‌روزرسانی تمام کارت‌ها
    public void RefreshAchievements()
    {
        if (!isInitialized) return;

        for (int i = 0; i < activeAchievements.Count; i++)
        {
            AchievementData data = activeAchievements[i];

            int currentProgress = GetProgress(data);
            bool claimed = DataManager.IsAchievementClaimed(data.id);

            cards[i].Refresh(currentProgress, claimed);
        }
    }

    // دریافت میزان پیشرفت بر اساس نوع دستاورد
    private int GetProgress(AchievementData data)
    {
        switch (data.type)
        {
            case AchievementType.KillCount:
                return DataManager.TotalKills;

            case AchievementType.Score:
                return DataManager.BestScore;

            default:
                return 0;
        }
    }

    // دریافت جایزه دستاورد
    private void ClaimAchievement(AchievementData data)
    {
        if (data == null) return;
        if (DataManager.IsAchievementClaimed(data.id))
        {
            RefreshAchievements();
            return;
        }

        // بررسی مجدد شرط برای جلوگیری از دریافت غیرمجاز
        int currentProgress = GetProgress(data);

        if (currentProgress < data.target)
        {
            RefreshAchievements();
            return;
        }

        // ثبت دریافت جایزه
        DataManager.MarkAchievementClaimed(data.id);

        // اضافه کردن سکه
        DataManager.AddGold(data.reward);

        // به‌روزرسانی کارت‌ها
        RefreshAchievements();
    }
}