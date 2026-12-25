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
    public string sceneName;

    [Space(10)]
    [Header("UI Panels")]
    public GameObject victoryPanel;
    public GameObject losePanel;
    public GameObject pausePanel;

    [Header("UI Elements")]
    public GameObject controllFreack;
    public Text allEnemysText;
    [SerializeField] private GameObject noAmmoPanel;

    [Header("All Enemys")]
    public int AllEnemys;
    public GameObject enemyHolder;

    private bool activePause;

    // آیا بازی تمام شده؟ (چه برد، چه باخت)
    public bool gameEnded;

    private void Update()
    {
        if (InputManager.instance.key_Esc)
            TogglePause();
    }

    // ---------------------------------------------------------
    // Pause
    // ---------------------------------------------------------
    public void TogglePause()
    {
        if (gameEnded)
            return;

        if (losePanel.activeSelf || victoryPanel.activeSelf)
            return;

        SetPause(!activePause);
    }

    private void SetPause(bool pause)
    {
        activePause = pause;
        Time.timeScale = pause ? 0 : 1;

        if (pausePanel != null)
            pausePanel.SetActive(pause);

        if (controllFreack != null)
            controllFreack.SetActive(!pause);
    }

    // ---------------------------------------------------------
    // تشخیص پایان مرحله
    // ---------------------------------------------------------
    public void OneEnemyDown()
    {
        if (gameEnded || AllEnemys <= 0)
            return;

        AllEnemys--;
        SetEnemyUI(AllEnemys);

        if (AllEnemys == 0)
            FinishMission(true);
    }

    // تمام مسیرهای برد و باخت از این متد عبور می‌کنند.
    // noAmmo فقط مشخص می‌کند قبل از پنل شکست، پیام اتمام مهمات نمایش داده شود.
    public void FinishMission(bool won, bool noAmmo = false)
    {
        if (gameEnded)
            return;

        gameEnded = true;
        activePause = false;
        Time.timeScale = 1f;

        // ثبت پاداش و امتیاز فقط یک بار و فقط برای برد یا باخت واقعی
        if (RoundManager.Instance != null)
            RoundManager.Instance.EndRound(won);

        if (controllFreack != null)
            controllFreack.SetActive(false);

        if (pausePanel != null)
            pausePanel.SetActive(false);

        // توقف کنترل بازیکن و آماده‌کردن اطلاعات نتیجه
        // صدای برد/باخت هنگام نمایش پنل نهایی پخش می‌شود تا با تصویر هم‌زمان باشد.
        if (Victory.instance != null)
        {
            Victory.instance.gameActive = false;
            Victory.instance.ShowRoundResult(won);
        }

        if (!won && noAmmo && noAmmoPanel != null)
        {
            noAmmoPanel.SetActive(true);
        }
        else if (noAmmoPanel != null)
        {
            // اگر آخرین پرتابه آخرین دشمن را از بین برد یا علت شکست چیز دیگری بود،
            // هشدار اتمام مهمات باید بسته شود.
            noAmmoPanel.SetActive(false);
        }

        StartCoroutine(ShowResultPanel(won, noAmmo));
    }

    // نمایش فوری هشدار به محض مصرف آخرین مهمات؛
    // پایان واقعی مرحله همچنان تا تعیین تکلیف پرتابه‌های در حال پرواز صبر می‌کند.
    public void ShowNoAmmoWarning()
    {
        if (gameEnded || noAmmoPanel == null)
            return;

        noAmmoPanel.SetActive(true);
    }

    // ---------------------------------------------------------
    // نمایش پنل نهایی
    // ---------------------------------------------------------
    private IEnumerator ShowResultPanel(bool won, bool noAmmo)
    {
        float delay = (won || noAmmo) ? 2f : 1f;
        yield return new WaitForSecondsRealtime(delay);

        Victory.instance.PlayResultAudio(won);

        if (noAmmo && noAmmoPanel != null)
            noAmmoPanel.SetActive(false);

        Time.timeScale = 0f;

        // نمایش پنل نهایی و پخش صدای همان نتیجه در یک فریم
        if (won)
        {
            if (victoryPanel != null)
                victoryPanel.SetActive(true);
        }
        else
        {
            if (losePanel != null)
                losePanel.SetActive(true);
        }

        if (Victory.instance != null)
            Victory.instance.PlayResultAudio(won);
    }

    // ---------------------------------------------------------
    // رابط کاربری تعداد دشمن‌های باقی‌مانده
    // ---------------------------------------------------------
    public void SetEnemyUI(int allEnemyValue)
    {
        if (allEnemysText != null)
            allEnemysText.text = allEnemyValue.ToString();
    }

    // ---------------------------------------------------------
    // دکمه‌های منو
    // ---------------------------------------------------------
    public void BackToMainMenu()
    {
        if (!gameEnded)
            DiscardUnfinishedRound();

        Time.timeScale = 1f;
        LoadingScene.instance.FastLoad("Hub");
    }

    public void RestatMission()
    {
        Time.timeScale = 1f;
        LoadingScene.instance.LoadNewScene(sceneName);
    }

    public void lose_Restart()
    {
        Time.timeScale = 1f;
        LoadingScene.instance.LoadNewScene(sceneName);
    }

    public void lose_Exit()
    {
        Time.timeScale = 1f;
        LoadingScene.instance.FastLoad("Hub");
    }

    public void Pause_Restart()
    {
        Time.timeScale = 1f;
        LoadingScene.instance.LoadNewScene(sceneName);
    }

    public void Pause_Resume()
    {
        SetPause(false);
    }

    // خروج مستقیم از پنل Pause؛ دور ناتمام بدون ثبت هیچ نتیجه‌ای کنار گذاشته می‌شود.
    public void Pause_Exit()
    {
        if (gameEnded)
            return;

        DiscardUnfinishedRound();

        Time.timeScale = 1f;
        LoadingScene.instance.FastLoad("Hub");
    }

    private void DiscardUnfinishedRound()
    {
        if (RoundManager.Instance != null)
            RoundManager.Instance.DiscardRound();

        gameEnded = true;
        activePause = false;

        if (Victory.instance != null)
            Victory.instance.gameActive = false;

        if (controllFreack != null)
            controllFreack.SetActive(false);

        if (pausePanel != null)
            pausePanel.SetActive(false);
    }
}
