using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// اسکریپت کارت دستاورد، فقط ظاهر کارت را مدیریت می‌کند
// از ذخیره‌سازی و طلا هیچ چیزی نمی‌داند
public class AchievementCard : MonoBehaviour
{
    [Header("اجزای کارت")]
    public TMP_Text goalText;  // متن بالا (text - goal)
    public TMP_Text infoText;  // متن پایین در پنل طلایی (text-info)
    public Button button;      // خود کارت که دکمه است

    [Header("رنگ متن پایین")]
    public Color progressColor = Color.gray;                  // در حال انجام
    public Color claimableColor = new Color(1f, 0.85f, 0f);   // قابل دریافت (زرد)
    public Color claimedColor = new Color(1f, 1f, 1f, 0.4f);  // دریافت شده

    private AchievementData data;             // دستاوردی که این کارت نشان می‌دهد
    private Action<AchievementData> onClaim;  // خبر دادن به اسکریپت اصلی هنگام دریافت
    private bool canClaim;                    // آیا الان می‌شود جایزه را گرفت؟

    // یک بار هنگام ساخته شدن کارت صدا زده می‌شود
    public void Setup(AchievementData data, Action<AchievementData> onClaim)
    {
        this.data = data;
        this.onClaim = onClaim;

        goalText.text = data.Title; // عنوان ثابت است و فقط یک بار نوشته می‌شود

        button.onClick.RemoveAllListeners(); // جلوگیری از اضافه شدن چندباره
        button.onClick.AddListener(OnClick);
    }

    // هر بار که منو باز می‌شود یا مقدارها عوض می‌شوند صدا زده می‌شود
    // current: پیشرفت فعلی (تعداد کشته‌ها یا امتیاز)، claimed: جایزه قبلاً گرفته شده یا نه
    public void Refresh(int current, bool claimed)
    {
        if (claimed)
        {
            // جایزه گرفته شده، دیگر نمی‌شود کلیک کرد
            infoText.text = "دریافت شد";
            infoText.color = claimedColor;
            button.interactable = false;
            canClaim = false;
        }
        else if (current >= data.target)
        {
            // شرط کامل شده و جایزه قابل دریافت است
            infoText.text = "دریافت " + data.reward + " سکه";
            infoText.color = claimableColor;
            button.interactable = true;
            canClaim = true;
        }
        else
        {
            // هنوز در حال انجام است، کلیک بی‌اثر است
            infoText.text = current + " از " + data.target;
            infoText.color = progressColor;
            button.interactable = true; // غیرفعال نمی‌کنیم تا کارت خاکستری نشود
            canClaim = false;
        }
    }

    // وقتی روی کارت کلیک می‌شود
    private void OnClick()
    {
        if (!canClaim) return; // اگر هنوز قابل دریافت نیست کاری نکن

        if (onClaim != null)
        {
            onClaim(data); // خبر بده، اسکریپت اصلی طلا را می‌دهد و ذخیره می‌کند
            BuyProcessEffect.instance.CloseEffectAudio();
        }
           
    }
}