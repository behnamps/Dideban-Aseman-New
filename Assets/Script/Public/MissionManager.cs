using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class MissionManager : MonoBehaviour
{
    #region Singleton Instance MissionManager
    public static MissionManager instance;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogWarning("More than one instance of MissionManager found!", this);
            Destroy(gameObject);
            return;
        }

        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
    #endregion

    [Header("Mission Info")]
    public int missionNumber;        // شماره‌ی این مرحله (از 1 شروع می‌شود)
    public string sceneName;        // اسمه سین مربوطه
    public string Season_KEY;        // کلید یکتای سیزن، مثلا "Season1"

    [Space(10)]
    [Header("UI Panels")]
    public GameObject victoryPanel;
    public GameObject losePanel;
    public GameObject pausePanel;
    public GameObject confirmExitPanel; // پنجره تأیید خروج از مرحله

    [Header("UI Elements")]
    public GameObject controllFreack;
    public Text allEnemysText;
    [SerializeField] private Text loseReasonText; // متن دلیل باخت داخل پنل باخت


    [Header("All Enemys")]
    public int AllEnemys;
    public GameObject enemyHolder;


    bool activePause;
    bool missionCompleted;

    // آیا بازی تمام شده؟ (چه برد، چه باخت)
    public bool gameEnded;

    void Update()
    {
        if (InputManager.instance.key_Esc)
            TogglePause();
    }

    // ---------------------------------------------------------
    // Pause / Quest panel
    // ---------------------------------------------------------
    public void TogglePause()
    {
        // اگر پنجره تأیید خروج باز است، Esc فقط آن را می‌بندد و بازی همچنان متوقف می‌ماند.
        if (confirmExitPanel != null && confirmExitPanel.activeSelf)
        {
            CancelExitConfirmation();
            return;
        }

        // بعد از پایان مرحله، حتی در فاصله‌ی کوتاه قبل از نمایش پنل هم توقف فعال نشود.
        if (gameEnded)
            return;

        // وقتی پنل برد یا باخت باز است، کلید Esc کاری نکند
        if (losePanel.activeSelf || victoryPanel.activeSelf)
            return;

        SetPause(!activePause);
    }

    void SetPause(bool pause)
    {
        activePause = pause;
        Time.timeScale = pause ? 0 : 1;
        pausePanel.SetActive(pause);

        controllFreack.SetActive(!pause);

        //foreach (var cfo in controllFreack_Objects)
        //{
        //    if (cfo != null)
        //        cfo.SetActive(!pause);
        //}
    }

    public void OneEnemyDown()
    {
        // اگر بازی تمام شده (مثلاً بازیکن مرده)، کاری نکن
        if (gameEnded || AllEnemys <= 0)
            return;

        AllEnemys--;
        SetEnemyUI(AllEnemys);

        if (AllEnemys == 0)
        {
            // پرچم را بالا ببر تا مرگ بعد از این، باخت ثبت نکند
            gameEnded = true;
            StartCoroutine(Finish_Mission());
        }
    }

    // باخت به دلیل تمام‌شدن مهمات در حالی که هنوز دشمن باقی مانده است
    public void LoseBecauseNoAmmo()
    {
        if (gameEnded || AllEnemys <= 0)
            return;

        gameEnded = true;
        activePause = false;

        if (RoundManager.Instance != null)
            RoundManager.Instance.EndRound(false);

        if (Victory.instance != null)
            Victory.instance.gameActive = false;

        if (controllFreack != null)
            controllFreack.SetActive(false);

        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (loseReasonText != null)
            loseReasonText.text = "شما موفق نشدید!\nمهمات شما تمام شد و هنوز دشمن باقی مانده است.";

        StartCoroutine(ShowLosePanel());
    }

    private IEnumerator ShowLosePanel()
    {
        yield return new WaitForSecondsRealtime(1f);
        Time.timeScale = 0f;

        if (Victory.instance != null)
            Victory.instance.ShowRoundResult(false);

        if (losePanel != null)
            losePanel.SetActive(true);
    }

    // ---------------------------------------------------------
    // پایان مرحله
    // ---------------------------------------------------------
    IEnumerator Finish_Mission()
    {
        yield return new WaitForSeconds(1);
        if(!Player.instance.playerIsLoose)
        {
            if (RoundManager.Instance != null)
                RoundManager.Instance.EndRound(true);

            if (Victory.instance != null)
                Victory.instance.ShowRoundResult(true);

            //GoldManager.instance.SetMissionReward(mission.missionReward);

            // جمع کل جایزه مرحله
            //GoldManager.instance.TotalReward();

            // ذخیره سکه جمع آوری شده در مرحله
            //GoldManager.instance.SetGold();

            // دشمنان نابود شده برای بخش دستاوردها

            // مرحله‌ی بعدی بر اساس شماره‌ی همین مرحله
            int nextMissionNumber = missionNumber + 1;

            // فقط اگه از پیشرفت قبلی بزرگ‌تره ذخیره کن، تا پیشرفت بازیکن عقب نره
            if (nextMissionNumber > GetCurrentActiveMission())
            {
                SecurePrefs.SetInt(ProgressKey(), nextMissionNumber);
                SecurePrefs.Save();
            }

            Debug.Log($"current Active Mission : {GetCurrentActiveMission()}");

            controllFreack.SetActive(false);
            victoryPanel.SetActive(true);

            Victory.instance.ShowVictory();
        }
    }

    // ---------------------------------------------------------
    // رابط کاربری تعداد کله کشته ها
    // ---------------------------------------------------------

    public void SetEnemyUI(int allEnemyValue)
    {
        allEnemysText.text = allEnemyValue.ToString();
    }


    // کلید پیشرفت هر سیزن جدا است، مثلا "currentActiveMission_Season1"
    private string ProgressKey()
    {
        return "currentActiveMission_" + Season_KEY;
    }

    // آخرین مرحله‌ای که کاربر در این سیزن بازش کرده (پیش‌فرض 1)
    private int GetCurrentActiveMission()
    {
        return SecurePrefs.GetInt(ProgressKey(), 1);
    }


    // ---------------------------------------------------------
    // دکمه‌های منو
    // ---------------------------------------------------------
    public void BackToMainMenu()
    {
        // هنگام بازی فعال، خروج باید از پنجره‌ی تأیید عبور کند.
        if (!gameEnded)
        {
            RequestExitToMenu();
            return;
        }

        // بعد از برد یا باخت، نتیجه قبلاً ثبت شده است؛ فقط به منو برگرد.
        Time.timeScale = 1;
        LoadingScene.instance.FastLoad("Hub");
    }

    public void RestatMission()
    {
        Time.timeScale = 1;
        LoadingScene.instance.LoadNewScene(sceneName);
    }

    // باخت
    public void lose_Restart()
    {
        Time.timeScale = 1;
        LoadingScene.instance.LoadNewScene(sceneName);
    }

    public void lose_Exit()
    {
        Time.timeScale = 1;
        LoadingScene.instance.FastLoad("Hub");
    }

    // توقف
    public void Pause_Restart()
    {
        Time.timeScale = 1;
        LoadingScene.instance.LoadNewScene(sceneName);
    }

    public void Pause_Resume()
    {
        if (confirmExitPanel != null && confirmExitPanel.activeSelf)
            return;

        SetPause(false);
    }

    public void Pause_Exit()
    {
        RequestExitToMenu();
    }

    // باز کردن پنجره تأیید خروج؛ بازی در حالت Pause باقی می‌ماند.
    public void RequestExitToMenu()
    {
        if (gameEnded)
            return;

        if (confirmExitPanel == null)
        {
            Debug.LogError("MissionManager: پنل confirmExitPanel در Inspector متصل نشده است.", this);
            return;
        }

        if (!activePause)
            SetPause(true);

        confirmExitPanel.SetActive(true);
    }

    // لغو خروج؛ فقط پنجره تأیید بسته می‌شود و بازی همچنان Pause می‌ماند.
    public void CancelExitConfirmation()
    {
        if (confirmExitPanel != null)
            confirmExitPanel.SetActive(false);
    }

    // خروج تأییدشده: دور کنار گذاشته می‌شود و هیچ نتیجه‌ای از آن ذخیره نمی‌شود.
    public void ConfirmExitToMenu()
    {
        if (gameEnded)
            return;

        if (RoundManager.Instance != null)
            RoundManager.Instance.DiscardRound();

        gameEnded = true;
        activePause = false;

        if (Victory.instance != null)
            Victory.instance.gameActive = false;

        if (controllFreack != null)
            controllFreack.SetActive(false);

        if (confirmExitPanel != null)
            confirmExitPanel.SetActive(false);

        if (pausePanel != null)
            pausePanel.SetActive(false);

        Time.timeScale = 1;
        LoadingScene.instance.FastLoad("Hub");
    }
}