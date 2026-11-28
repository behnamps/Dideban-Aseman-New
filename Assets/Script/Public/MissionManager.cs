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
    public string sceneName;        // اسمه سین مربوطه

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


    bool activePause;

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

        if (noAmmoPanel != null)
            noAmmoPanel.SetActive(true);

        StartCoroutine(ShowLosePanel());
    }

    private IEnumerator ShowLosePanel()
    {
        yield return new WaitForSecondsRealtime(2f);
        Time.timeScale = 0f;

        noAmmoPanel.SetActive(false);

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
        if (!Player.instance.playerIsLoose)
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


    // ---------------------------------------------------------
    // دکمه‌های منو
    // ---------------------------------------------------------
    public void BackToMainMenu()
    {
        // اگر این تابع هنگام بازی فعال صدا زده شد، دور ناتمام را بدون ثبت نتیجه کنار بگذار.
        if (!gameEnded)
            DiscardUnfinishedRound();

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
        SetPause(false);
    }

    // خروج مستقیم از پنل Pause؛ دور ناتمام بدون ثبت هیچ نتیجه‌ای کنار گذاشته می‌شود.
    public void Pause_Exit()
    {
        if (gameEnded)
            return;

        DiscardUnfinishedRound();

        Time.timeScale = 1;
        LoadingScene.instance.FastLoad("Hub");
    }

    // اطلاعات موقت دور را دور می‌ریزد؛ هیچ سکه، کشتار یا امتیازی تغییر نمی‌کند.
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