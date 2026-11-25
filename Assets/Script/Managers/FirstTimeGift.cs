using UnityEngine;

// هدیه‌ی بار اول: فقط یک بار، اولین باری که بازی باز می‌شود
// فقط سکه و امتیاز اولیه می‌دهد (مهمات دیگر ذخیره نمی‌شود)
// روی یک آبجکت در صحنه‌ی منو بگذار (می‌تواند همان MenuManager باشد)
public class FirstTimeGift : MonoBehaviour
{
    [Header("مقدار هدیه")]
    public int giftGold = 500;          // سکه
    public int giftScore = 100;         // امتیاز

    private void Start()
    {
        GiveGiftIfFirstTime();
    }

    private void GiveGiftIfFirstTime()
    {
        // اگر قبلاً هدیه داده شده، کاری نکن
        if (DataManager.IsFirstGiftGiven()) return;

        // اول پرچم را بزن تا اگر وسط کار بازی بسته شد دوباره هدیه داده نشود
        DataManager.MarkFirstGiftGiven();

        DataManager.AddGold(giftGold);
        DataManager.AddScore(giftScore);
    }
}