using UnityEngine;

// اطلاعات یک مرحله به شکل فایل قابل درگ و دراپ
// از منوی Create > Game > Level Data ساخته می‌شود
[CreateAssetMenu(fileName = "Level_", menuName = "Game/Level Data")]
public class LevelData : ScriptableObject
{
    [Header("شناسه (یکتا و ثابت؛ بعد از انتشار تغییرش نده)")]
    public int levelId;

    [Header("نمایش")]
    public string title;            // اسم مأموریت
    [TextArea(2, 5)]
    public string story;            // داستان کوتاه (دو سه خط)
    public Sprite previewImage;     // عکس مرحله (اگر خالی باشد، کادر عکس مخفی می‌شود)

    [Header("صحنه")]
    public string sceneName;        // اسم صحنه‌ی بازی (باید در Build Settings باشد)

    [Header("شرط‌های دسترسی")]
    public int requiredScore;       // امتیاز لازم برای ورود (0 یعنی بدون شرط)
    public int goldPrice;           // قیمت خرید یک‌باره‌ی مرحله (0 یعنی رایگان)
    public bool keepUnlocked;       // با رسیدن به امتیاز، برای همیشه باز بماند

    [Header("هزینه‌ی هر بار ورود")]
    public int entryFee;            // سکه‌ای که با هر بار زدن دکمه‌ی شروع کم می‌شود (0 یعنی رایگان)

    [Header("پاداش برد")]
    public int winScoreMin = 200;   // کمترین امتیاز بعد از برد
    public int winScoreMax = 300;   // بیشترین امتیاز بعد از برد
    public int winGoldMin = 100;    // کمترین سکه بعد از برد
    public int winGoldMax = 150;    // بیشترین سکه بعد از برد

    [Header("جریمه‌ی باخت (فقط امتیاز)")]
    public int loseScoreMin = 50;   // کمترین امتیازی که کم می‌شود
    public int loseScoreMax = 100;  // بیشترین امتیازی که کم می‌شود

    // سکه‌ی هر دشمن در دیتای خود دشمن است و اینجا نیست
}