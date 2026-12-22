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
    public bool keepUnlocked;       // فقط برای مراحل رایگان امتیازی: پس از رسیدن به امتیاز، برای همیشه باز بماند

    [Header("هزینه‌ی هر بار ورود")]
    public int entryFee;            // سکه‌ای که با هر بار زدن دکمه‌ی شروع کم می‌شود (0 یعنی رایگان)

    [Range(1, 4)] public int randomWeaponCount = 1;   // تعداد سلاح هر مرحله (مرحله ۱: یک، مرحله ۲: دو)

    [Header("پاداش برد")]
    public int winScore = 300;   // امتیاز برد
    public int winGold = 150;    // سکه برد

    [Header("جریمه‌ی باخت (فقط امتیاز)")]
    public int loseScore = 50;   //  امتیازی که کم می‌شود

    // سکه‌ی هر دشمن در دیتای خود دشمن است و اینجا نیست
}