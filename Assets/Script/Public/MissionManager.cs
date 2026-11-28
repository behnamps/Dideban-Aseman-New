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

        // به‌روزرسانی اطلاعات نتیجه و پخش صدای مخصوص برد یا باخت
        if (Victory.instance != null)
        {
            Victory.instance.gameActive = false;
            Victory.instance.ShowRoundResult(won);
            Victory.instance.PlayResultAudio(won);
        }

        if (won)
        {
            SaveMissionProgress();
        }
        else if (noAmmo && noAmmoPanel != null)
        {
            noAmmoPanel.SetActive(true);
        }

        StartCoroutine(ShowResultPanel(won, noAmmo));
    }

    // ---------------------------------------------------------
    // نمایش پنل نهایی
    // ---------------------------------------------------------
    private IEnumerator ShowResultPanel(bool won, bool noAmmo)
    {
        float delay = noAmmo ? 2f : 1f;
        yield return new WaitForSecondsRealtime(delay);

        if (noAmmoPanel != null)
            noAmmoPanel.SetActive(false);

        Time.timeScale = 0f;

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
    }

    // ذخیره پیشرفت مرحله فقط در صورت پیروزی
    private void SaveMissionProgress()
    {
        int nextMissionNumber = GetCurrentActiveMission() + 1;
        string key = ProgressKey();

        int currentActiveMission = SecurePrefs.GetInt(key, 1);
        if (nextMissionNumber > currentActiveMission)
        {
            SecurePrefs.SetInt(key, nextMissionNumber);
            SecurePrefs.Save();
        }
    }

    // ---------------------------------------------------------
    // رابط کاربری تعداد دشمن‌های باقی‌مانده
    // ---------------------------------------------------------
    public void SetEnemyUI(int allEnemyValue)
    {
        if (allEnemysText != null)
            allEnemysText.text = allEnemyValue.ToString();
    }

    private string ProgressKey()
    {
        return "currentActiveMission_" + Season_KEY;
    }

    // شناسه فعلی مأموریت در فصل
    private int GetCurrentActiveMission()
    {
        return SecurePrefs.GetInt(ProgressKey(), 1);
    }

    // برای سازگاری با محل قبلی ذخیره پیشرفت فصل
    public string Season_KEY;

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
