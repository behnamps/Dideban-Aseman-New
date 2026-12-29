using TMPro;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

// مدیر رابط کاربری منوی اصلی
// روی یک آبجکت در صحنه‌ی منو (مثلاً MenuManager) قرار می‌گیرد

[NoAutoStaticsCleanup]
public class MenuUIManager : MonoBehaviour
{

    #region Singleton Instance

    public static MenuUIManager instance;

    private void Awake()
    {
        if (instance != null)
        {
            return;
        }

        instance = this;
    }

    #endregion



    [Header("نمایش سکه و امتیاز")]
    public TMP_Text goldText;
    public TMP_Text scoreText;


    // ------------------------------------------------------------
    // ثبت و حذف گوش‌دادن به تغییرات داده
    // ------------------------------------------------------------

    private void OnEnable()
    {
        DataManager.OnGoldChanged += OnDataChanged;
        DataManager.OnScoreChanged += OnDataChanged;
    }

    private void OnDisable()
    {
        DataManager.OnGoldChanged -= OnDataChanged;
        DataManager.OnScoreChanged -= OnDataChanged;
    }

    private void Start()
    {
        RefreshTopBar();
    }


    // ------------------------------------------------------------
    // رویدادهای تغییر داده
    // ------------------------------------------------------------
    private void OnDataChanged(int newValue)
    {
        RefreshTopBar();
    }

    // نمایش سکه و امتیاز در بالای منو
    private void RefreshTopBar()
    {
        if (goldText != null) goldText.text = DataManager.Gold.ToString();
        if (scoreText != null) scoreText.text = DataManager.Score.ToString();
    }
}