using System;
using UnityEngine;

// نوع شرط دستاورد
public enum AchievementType
{
    KillCount, // مجموع دشمن‌های کشته‌شده در کل بازی
    Score      // بالاترین امتیاز
}

// اطلاعات یک دستاورد، Serializable است تا در اینسپکتور قابل تنظیم باشد
[Serializable]
public class AchievementData
{
    public string id;            // شناسه یکتا (مثلاً kill_200)، برای ذخیره "گرفته شده" استفاده می‌شود
    public AchievementType type; // نوع شرط
    public int target;           // عدد هدف
    public int reward;           // مقدار جایزه (سکه)

    // عنوانی که روی کارت نمایش داده می‌شود
    public string Title
    {
        get
        {
            switch (type)
            {
                case AchievementType.KillCount:
                    return "نابودی " + target + " نیروی دشمن";
                case AchievementType.Score:
                    return "رسیدن به " + target + " امتیاز";
                default:
                    return "";
            }
        }
    }
}