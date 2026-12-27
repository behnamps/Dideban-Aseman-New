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


    [Header("مرحله‌ها (به ترتیب نمایش)")]
    public LevelData[] levels;

    [Header("دکمه‌های انتخاب مأموریت (به همان ترتیب مرحله‌ها)")]
    public Button[] missionSelectionButtons;

    private const string LastSelectedMissionKey = "LastSelectedMissionIndex";

    [Header("نمایش سکه و امتیاز")]
    public TMP_Text goldText;
    public TMP_Text scoreText;

    [Header("پنل انتخاب شش مأموریت")]
    public GameObject missionSelectionPanel; // پنلی که شش دکمه‌ی انتخاب مأموریت داخل آن است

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

    [Header("ظاهر مراحل قفل‌شده")]
    [Tooltip("این رنگ به‌صورت Tint روی رنگ اصلی دکمه‌های مراحل قفل‌شده اعمال می‌شود.")]
    public Color lockedMissionColorTint = new Color(0.72f, 0.72f, 0.72f, 1f);

    // رنگ اصلی دکمه‌های انتخاب مأموریت برای بازگرداندن ظاهر مراحل آزاد
    private ColorBlock[] missionSelectionDefaultColors;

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
        CacheMissionSelectionButtonColors();
        RefreshMissionSelectionButtons();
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

        SecurePrefs.SetInt(LastSelectedMissionKey, levelIndex);
        SecurePrefs.Save();

        // پاپ‌آپ قوانین از مرحله‌ی قبلی باز نماند
        if (rulesPanel != null) rulesPanel.SetActive(false);

        // پنل انتخاب مأموریت‌ها مخفی شود.
        if (missionSelectionPanel != null)
            missionSelectionPanel.SetActive(false);

        missionPanel.SetActive(true);
        RefreshMissionPanel();
    }

    public void CloseMissionPanel()
    {
        currentLevel = -1;
        if (rulesPanel != null) rulesPanel.SetActive(false);
        missionPanel.SetActive(false);

        // پنل انتخاب مأموریت‌ها دوباره نمایش داده شود.
        if (missionSelectionPanel != null)
            missionSelectionPanel.SetActive(true);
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
    // ترتیب چک: اول خریده‌شده، بعد امتیاز، بعد خرید
    // ------------------------------------------------------------
    private LevelState GetState(LevelData info)
    {
        // اگر قبلاً دائمی باز شده، باز است (امتیاز دیگر مهم نیست)
        if (DataManager.IsLevelUnlocked(info.levelId))
            return LevelState.Open;

        // مرحله‌ی بدون شرط امتیاز و بدون قیمت خرید، همیشه باز است
        if (info.requiredScore <= 0 && info.goldPrice <= 0)
            return LevelState.Open;

        // مرحله‌ی اول: اگر امتیاز کافی نیست، قفل است
        if (DataManager.Score < info.requiredScore)
            return LevelState.LockedByScore;

        // مرحله‌ی دوم: امتیاز کافی است ولی قیمت خرید دارد، پس باید خریده شود
        if (info.goldPrice > 0)
            return LevelState.Purchasable;

        // فقط شرط امتیاز داشت و به آن رسیده: باز است
        // اگر keepUnlocked تیک دارد، برای همیشه ذخیره می‌شود
        if (info.keepUnlocked)
            DataManager.UnlockLevel(info.levelId);

        return LevelState.Open;
    }

    // رنگ اولیه‌ی دکمه‌ها ذخیره می‌شود تا بعد از باز شدن مرحله، ظاهر اصلی برگردد.
    private void CacheMissionSelectionButtonColors()
    {
        if (missionSelectionButtons == null)
            return;

        missionSelectionDefaultColors = new ColorBlock[missionSelectionButtons.Length];

        for (int i = 0; i < missionSelectionButtons.Length; i++)
        {
            if (missionSelectionButtons[i] != null)
                missionSelectionDefaultColors[i] = missionSelectionButtons[i].colors;
        }
    }

    // دکمه‌های همه‌ی مراحل فعال‌اند؛ مراحل قفل‌شده فقط ظاهر خاکستری‌تری دارند.
    // ترتیب این آرایه باید با آرایه‌ی levels یکسان باشد.
    private void RefreshMissionSelectionButtons()
    {
        if (missionSelectionButtons == null || levels == null)
            return;

        int count = Mathf.Min(missionSelectionButtons.Length, levels.Length);


        for (int i = 0; i < count; i++)
        {
            Button button = missionSelectionButtons[i];
            LevelData info = levels[i];

            if (button == null || info == null)
                continue;

            // حتی مرحله‌ی قفل‌شده هم باید باز شود تا شرایط آن نمایش داده شود.
            button.interactable = true;

            if (missionSelectionDefaultColors == null || i >= missionSelectionDefaultColors.Length)
                continue;

            ColorBlock colors = missionSelectionDefaultColors[i];

            if (GetState(info) == LevelState.LockedByScore)
            {
                colors.normalColor *= lockedMissionColorTint;
                colors.highlightedColor *= lockedMissionColorTint;
                colors.pressedColor *= lockedMissionColorTint;
                colors.selectedColor *= lockedMissionColorTint;
                colors.disabledColor *= lockedMissionColorTint;
            }

            // برای مراحل آزاد/قابل خرید، رنگ اصلی دکمه حفظ می‌شود.
            button.colors = colors;
        }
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

    // متن شروط ورود (امتیاز لازم، قیمت خرید، هزینه‌ی هر بار ورود)
    private string BuildRequirementsText(LevelData info)
    {
        string text = "";

        if (info.requiredScore > 0)
            text += "حداقل امتیاز: " + info.requiredScore + "\n";

        if (info.goldPrice > 0)
            text += "قیمت خرید مرحله: " + info.goldPrice + " سکه\n";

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

        //// مهمات
        //text += "\n• مهماتی که مصرف می‌شود برنمی‌گردد";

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
            // تلاش برای خرید مرحله
            if (DataManager.TrySpendGold(info.goldPrice))
            {
                // خرید موفق: برای همیشه باز می‌شود
                DataManager.UnlockLevel(info.levelId);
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

        // بارگذاری از مسیر LoadingScene تا پنل لودینگ نمایش داده شود.
        if (LoadingScene.instance != null)
        {
            LoadingScene.instance.LoadNewScene(info.sceneName);
        }
        else
        {
            Debug.LogError("LoadingScene در صحنه Hub فعال نیست یا Instance آن ساخته نشده است.");
            mainButton.interactable = true;
        }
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
        RefreshMissionSelectionButtons();
        RefreshMissionPanel();
    }

    private void OnLevelUnlockedEvent(int levelId)
    {
        RefreshMissionSelectionButtons();
        RefreshMissionPanel();
    }

    // GameManager هنگام بازگشت از مأموریت، آخرین مأموریت انتخاب‌شده را بازیابی می‌کند.
    public void RestoreLastSelectedMission()
    {
        int lastIndex = SecurePrefs.GetInt(LastSelectedMissionKey, -1);

        if (lastIndex < 0 || levels == null || lastIndex >= levels.Length)
            return;

        OpenMission(lastIndex);
    }

    // نمایش سکه و امتیاز در بالای منو
    private void RefreshTopBar()
    {
        if (goldText != null) goldText.text = DataManager.Gold.ToString();
        if (scoreText != null) scoreText.text = DataManager.Score.ToString();
    }
}