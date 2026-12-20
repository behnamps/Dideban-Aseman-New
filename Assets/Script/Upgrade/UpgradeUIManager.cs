using TMPro;
using UnityEngine;
using UnityEngine.UI;

// این کامپوننت قدیمی دیگر منطق ارتقا را اجرا نمی‌کند.
// تمام دکمه‌ها، متن‌ها، قیمت‌ها و خرید ارتقاها اکنون در MenuUpgradeManager مرکزی مدیریت می‌شوند.
// برای سازگاری با صحنه‌هایی که هنوز این کامپوننت را دارند، کلاس فعلاً نگه داشته شده است.
// پس از اتصال کارت‌ها به MenuUpgradeManager، این کامپوننت‌ها را از کارت‌های قدیمی حذف کن.
public class UpgradeUIManager : MonoBehaviour
{
    [HideInInspector] public UpgradeData data;
    [HideInInspector] public Button cardButton;
    [HideInInspector] public TMP_Text currentLevelText;
    [HideInInspector] public TMP_Text nextLevelText;
    [HideInInspector] public TMP_Text costText;
    [HideInInspector] public GameObject shopPanel;
}