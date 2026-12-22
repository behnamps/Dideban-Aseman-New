using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// مدیر رابط کاربری منوی اصلی
// روی یک آبجکت در صحنه‌ی منو (مثلاً MenuManager) قرار می‌گیرد
public class MenuUIManager : MonoBehaviour
{
    [Header("مرحله‌ها (به ترتیب نمایش)")]
    public LevelData[] levels;

    [Header("نمایش سکه و امتیاز")]
    public TMP_Text goldText;
    public TMP_Text scoreText;

    [Header("پنجره‌ی مأموریت")]
    public GameObject missionPanel;
    public TMP_Text missionTitleText;
    public Image missionPreviewImage;         // عکس مرحله
    public TMP_Text missionStoryText;         // داستان کوتاه
    public TMP_Text missionRequirementsText;  // شروط ورود (امتیاز، قیمت، هزینه‌ی ورود)
    public Button mainButton;                 // دکمه‌ی قفل، خرید یا شروع (یکی است)
    public TMP_Text mainButtonText;
    public GameObject lockIcon;               // قفل کوچک کنار دکمه
    public Button rulesButton;                // دکمه‌ی «قوانین و پاداش»
    public Button closeButton;

    [Header("پاپ‌آپ قوانین")]
    public GameObject rulesPanel;
    public TMP_Text missionRulesText;         // متن برد، باخت و پاداش
    public Button rulesCloseButton;

    [Header("فروشگاه (اختیاری)")]
    public GameObject shopPanel;              // وقتی سکه کم بود باز می‌شود

    // وضعیت‌های ممکن برای یک مرحله
    private enum LevelState { Open, LockedByScore, Purchasable }

    // مرحله‌ای که الان پنجره‌اش باز است (-1 یعنی هیچ)
    private int currentLevel = -1;

    // ------------------------------------------------------------
    // ثبت و حذف گوش‌دادن به تغییرات داده
    // ------------------------------------------------------------

    private void OnEnable()
    {
        DataManager.OnGoldChanged += OnDataChanged;
        DataManager.OnScoreChanged += OnDataChanged;
        DataManager.OnLevelUnlocked += OnLevelUnlockedEvent;
    }

    private void OnDisable()
    {
        DataManager.OnGoldChanged -= OnDataChanged;
        DataManager.OnScoreChanged -= OnDataChanged;
        DataManager.OnLevelUnlocked -= OnLevelUnlockedEvent;
    }

    private void Start()
    {
        mainButton.onClick.AddListener(OnMainButtonClicked);
        closeButton.onClick.AddListener(CloseMissionPanel);

        if (rulesButton != null) rulesButton.onClick.AddListener(OpenRules);
        if (rulesCloseButton != null) rulesCloseButton.onClick.AddListener(CloseRules);

        missionPanel.SetActive(false);
        if (rulesPanel != null) rulesPanel.SetActive(false);
        if (shopPanel != null) shopPanel.SetActive(false);

        RefreshTopBar();
    }

    // ------------------------------------------------------------
    // این تابع را به دکمه‌های مرحله در منو وصل کن
    // OnClick -> MenuManager -> OpenMission (با جای مرحله در آرایه: 0، 1، 2)
    // ------------------------------------------------------------
    public void OpenMission(int levelIndex)
    {
        if (levels == null) return;
        if (levelIndex < 0 || levelIndex >= levels.Length) return;
        if (levels[levelIndex] == null) return;

        currentLevel = levelIndex;

        // پاپ‌آپ قوانین از مرحله‌ی قبلی باز نماند
        if (rulesPanel != null) rulesPanel.SetActive(false);

        missionPanel.SetActive(true);
        RefreshMissionPanel();
    }

    public void CloseMissionPanel()
    {
        currentLevel = -1;
        if (rulesPanel != null) rulesPanel.SetActive(false);
        missionPanel.SetActive(false);
    }

    // باز و بسته کردن پاپ‌آپ قوانین
    public void OpenRules()
    {
        if (currentLevel < 0) return;
        if (rulesPanel == null) return;

        rulesPanel.SetActive(true);
    }

    public void CloseRules()
    {
        if (rulesPanel != null) rulesPanel.SetActive(false);
    }

    // ------------------------------------------------------------
    // محاسبه‌ی وضعیت مرحله
    // خرید یک‌باره و صلاحیت ورود بر اساس امتیاز فعلی، جداگانه بررسی می‌شوند.
    // ------------------------------------------------------------
    private LevelState GetState(LevelData info)
    {
        bool isPaidLevel = info.goldPrice > 0;
        bool isPurchased = DataManager.IsLevelPurchased(info.levelId);

        // سازگاری با نسخه‌های قبلی:
        // قبلاً خرید مرحله در level_unlocked ذخیره می‌شد.
        // آن وضعیت را به خرید یک‌باره منتقل می‌کنیم تا بازیکن مجبور به خرید مجدد نشود.
        if (isPaidLevel && !isPurchased && DataManager.IsLevelUnlocked(info.levelId))
        {
            DataManager.MarkLevelPurchased(info.levelId);
            isPurchased = true;
        }

        // بازشدن دائمی فقط برای مرحله‌هایی است که خرید یک‌باره ندارند.
        if (!isPaidLevel && DataManager.IsLevelUnlocked(info.levelId))
            return LevelState.Open;

        // شرط امتیاز همیشه بر اساس امتیاز فعلی بررسی می‌شود؛
        // حتی اگر بازیکن قبلاً مرحله‌ی پولی را خریده باشد.
        if (info.requiredScore > 0 && DataManager.Score < info.requiredScore)
            return LevelState.LockedByScore;

        // مرحله‌ی پولی: اگر قبلاً خریده شده، فقط شرط امتیاز باقی می‌ماند.
        if (isPaidLevel)
            return isPurchased ? LevelState.Open : LevelState.Purchasable;

        // مرحله‌ی رایگانِ امتیازی
        // keepUnlocked مشخص می‌کند پس از اولین رسیدن به امتیاز، دائمی باز بماند یا نه.
        if (info.requiredScore > 0 && info.keepUnlocked)
            DataManager.UnlockLevel(info.levelId);

        return LevelState.Open;
    }

    // ------------------------------------------------------------
    // به‌روز کردن پنجره‌ی مأموریت (عکس، دکمه، قفل و متن‌ها)
    // ------------------------------------------------------------
    private void RefreshMissionPanel()
    {
        if (currentLevel < 0) return;

        LevelData info = levels[currentLevel];
        LevelState state = GetState(info);

        missionTitleText.text = info.title;
        missionStoryText.text = info.story;

        // عکس مرحله؛ اگر عکسی نیست، کادرش مخفی می‌شود
        if (missionPreviewImage != null)
        {
            missionPreviewImage.sprite = info.previewImage;
            missionPreviewImage.gameObject.SetActive(info.previewImage != null);
        }

        // شروط ورود (همیشه جلوی چشم بازیکن)
        if (missionRequirementsText != null)
            missionRequirementsText.text = BuildRequirementsText(info);

        // متن قوانین (داخل پاپ‌آپ، از روی اعداد LevelData ساخته می‌شود)
        if (missionRulesText != null)
            missionRulesText.text = BuildRulesText(info);

        // دکمه‌ی اصلی: متن خودش دلیل قفل بودن را می‌گوید
        switch (state)
        {
            case LevelState.Open:
                mainButton.interactable = true;
                mainButtonText.text = BuildStartButtonText(info);
                if (lockIcon != null) lockIcon.SetActive(false);
                break;

            case LevelState.LockedByScore:
                // دکمه قفل است، هیچ اتفاقی نمی‌افتد و دلیلش روی دکمه نوشته می‌شود
                mainButton.interactable = false;
                mainButtonText.text = "قفل: " + info.requiredScore
                    + " امتیاز لازم است (امتیاز شما: " + DataManager.Score + ")";
                if (lockIcon != null) lockIcon.SetActive(true);
                break;

            case LevelState.Purchasable:
                mainButton.interactable = true;
                mainButtonText.text = "خرید مرحله (" + info.goldPrice + " سکه)";
                if (lockIcon != null) lockIcon.SetActive(false);
                break;
        }
    }

    // متن دکمه‌ی شروع؛ اگر ورودی دارد مبلغ را هم نشان می‌دهد
    private string BuildStartButtonText(LevelData info)
    {
        if (info.entryFee > 0)
            return "شروع مأموریت (" + info.entryFee + " سکه)";

        return "شروع مأموریت";
    }

    // متن شروط ورود (امتیاز لازم، وضعیت خرید، هزینه‌ی هر بار ورود)
    private string BuildRequirementsText(LevelData info)
    {
        string text = "";

        if (info.requiredScore > 0)
            text += "حداقل امتیاز فعلی برای ورود: " + info.requiredScore + "\n";

        if (info.goldPrice > 0)
        {
            if (DataManager.IsLevelPurchased(info.levelId))
                text += "خرید مرحله: انجام شده (نیازی به خرید مجدد نیست)\n";
            else
                text += "خرید یک‌باره‌ی مرحله: " + info.goldPrice + " سکه\n";
        }

        if (info.entryFee > 0)
        {
            text += "<b>هزینه‌ی هر بار ورود: " + info.entryFee + " سکه</b>\n";
            text += "<b>این مبلغ همان لحظه‌ی زدن دکمه‌ی شروع، قبل از ورود به مرحله کم می‌شود.</b>";
        }

        // اگر هیچ شرطی نبود
        if (text == "")
            text = "بدون پیش‌نیاز و رایگان";

        return text.TrimEnd('\n');
    }

    // متن قوانین (برد، باخت، دشمن‌ها، مهمات)؛ اعداد از LevelData خوانده می‌شود
    // متن قوانین (برد، باخت، دشمن‌ها، مهمات)؛ اعداد از LevelData خوانده می‌شود
    private string BuildRulesText(LevelData info)
    {
        string text = "پاداش و قوانین:";

        // برد (عدد ثابت)
        text += "\n• برد: " + info.winScore + " امتیاز"
              + " و " + info.winGold + " سکه";

        // باخت (فقط امتیاز، عدد ثابت)
        text += "\n• باخت: " + info.loseScore + " امتیاز از شما کم می‌شود (سکه کم نمی‌شود)";

        // دشمن‌ها (بدون عدد)
        text += "\n• نابودی هر دشمن، بسته به نوع آن، سکه می‌دهد";

        // امتیاز فقط با پایان مرحله
        text += "\n• امتیاز فقط با پیروزی در مرحله به دست می‌آید";

        // مهمات
        text += "\n• مهماتی که مصرف می‌شود برنمی‌گردد";

        return text;
    }

    // ------------------------------------------------------------
    // کلیک دکمه‌ی اصلی (شروع یا خرید)
    // ------------------------------------------------------------
    private void OnMainButtonClicked()
    {
        if (currentLevel < 0) return;

        LevelData info = levels[currentLevel];
        LevelState state = GetState(info);

        if (state == LevelState.Open)
        {
            StartLevel(info);
        }
        else if (state == LevelState.Purchasable)
        {
            // تلاش برای خرید یک‌باره‌ی مرحله
            if (DataManager.TrySpendGold(info.goldPrice))
            {
                // مالکیت خرید ذخیره می‌شود؛ شرط امتیاز فعلی همچنان در هر ورود بررسی خواهد شد.
                DataManager.MarkLevelPurchased(info.levelId);
                RefreshMissionPanel();
            }
            else
            {
                // سکه کافی نیست: فروشگاه باز می‌شود
                OpenShop();
            }
        }
        // حالت قفل: هیچ اتفاقی نمی‌افتد
    }

    // شروع مرحله: اول هزینه‌ی ورود کم می‌شود، بعد لودینگ
    private void StartLevel(LevelData info)
    {
        if (info.entryFee > 0)
        {
            // اگر سکه کافی نباشد، صحنه لود نمی‌شود و فروشگاه باز می‌شود
            if (!DataManager.TrySpendGold(info.entryFee))
            {
                OpenShop();
                return;
            }
        }

        // جلوگیری از کلیک دوباره (که دوبار سکه کم نشود)
        mainButton.interactable = false;

        SceneManager.LoadScene(info.sceneName);
    }

    private void OpenShop()
    {
        if (shopPanel != null) shopPanel.SetActive(true);
    }

    // ------------------------------------------------------------
    // رویدادهای تغییر داده
    // ------------------------------------------------------------
    private void OnDataChanged(int newValue)
    {
        RefreshTopBar();
        RefreshMissionPanel();
    }

    private void OnLevelUnlockedEvent(int levelId)
    {
        RefreshMissionPanel();
    }

    // نمایش سکه و امتیاز در بالای منو
    private void RefreshTopBar()
    {
        if (goldText != null) goldText.text = DataManager.Gold.ToString();
        if (scoreText != null) scoreText.text = DataManager.Score.ToString();
    }
}