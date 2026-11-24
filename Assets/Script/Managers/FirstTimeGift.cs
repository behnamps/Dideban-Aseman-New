using UnityEngine;

// هدیه‌ی بار اول: فقط یک بار، اولین باری که بازی باز می‌شود
// روی یک آبجکت در صحنه‌ی منو بگذار (می‌تواند همان MenuManager باشد)
public class FirstTimeGift : MonoBehaviour
{
    [Header("مقدار هدیه")]
    public int giftGold = 500;          // سکه
    public int giftScore = 100;         // امتیاز

    [Header("مهمات هدیه برای هر سلاح (به ترتیب شماره‌ی سلاح)")]
    // تیربار 0، راکت 1، رهگیر 2، توپ 40 میلی‌متری 3
    // تیربار رایگان است، پس مقدارش را 0 بگذار
    public int[] giftAmmo = new int[DataManager.WeaponCount] { 0, 2, 2, 2 };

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

        // مهمات هر سلاح
        for (int i = 0; i < giftAmmo.Length && i < DataManager.WeaponCount; i++)
        {
            DataManager.AddAmmo(i, giftAmmo[i]);
        }
    }
}