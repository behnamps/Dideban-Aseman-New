using System;
using UnityEngine;
using UnityEngine.UI;

public enum MissionType
{
    Free,
    Premium
}

public class buttenAction : MonoBehaviour
{
    // رویداد خرید سیزن
    public static event Action<string> OnSeasonPurchased;

    public int missionNumber;
    public string sceneName;
    public string Season_KEY;
    public MissionType missionType;

    public Text missionTitle;
    public GameObject lockPanel;
    public Button startButton;
    public Button buyButton;

    private enum ButtonState
    {
        LockedByProgress,
        NeedPurchase,
        Open
    }

    private void Awake()
    {
        startButton.onClick.AddListener(StartMission);
        missionTitle.text = $" {missionNumber} ÌIÎj SÄn¼¶I¶";
    }

    private void OnEnable()
    {
        OnSeasonPurchased += HandleSeasonPurchased;
        Refresh();
    }

    private void OnDisable()
    {
        OnSeasonPurchased -= HandleSeasonPurchased;
    }

    // ---------- پیشرفت و خرید ----------

    private string ProgressKey()
    {
        return "currentActiveMission_" + Season_KEY;
    }

    private int GetCurrentActiveMission()
    {
        return SecurePrefs.GetInt(ProgressKey(), 1);
    }

    private bool IsSeasonBought()
    {
        return SecurePrefs.GetInt(Season_KEY, 0) == 1;
    }

    // ---------- تعیین وضعیت دکمه ----------

    private ButtonState GetState()
    {
        // 1) اگر سیزن پریمیوم خریداری نشده، خرید را نمایش بده
        // حتی اگر بازیکن هنوز به این مرحله نرسیده باشد
        if (missionType == MissionType.Premium && !IsSeasonBought())
            return ButtonState.NeedPurchase;

        // 2) اگر سیزن خریداری شده یا مرحله رایگان است،
        // پیشرفت بازیکن را بررسی کن
        if (missionNumber > GetCurrentActiveMission())
            return ButtonState.LockedByProgress;

        // 3) مرحله قابل شروع است
        return ButtonState.Open;
    }

    // ---------- به‌روزرسانی ظاهر دکمه ----------

    private void Refresh()
    {
        ButtonState state = GetState();

        lockPanel.SetActive(state != ButtonState.Open);

        // فقط برای سیزن پریمیوم خریداری‌نشده
        buyButton.gameObject.SetActive(state == ButtonState.NeedPurchase);
    }

    // ---------- شروع مرحله ----------

    public void StartMission()
    {
        if (GetState() != ButtonState.Open) return;

        //EnergySystem.instance.EnergyUse();
        SecurePrefs.SetInt("ClickedMissionNumber", missionNumber);

        LoadingScene.instance.LoadNewScene(sceneName);
    }

    // ---------- بعد از خرید موفق ----------

    public static void SeasonPurchased(string seasonKey)
    {
        SecurePrefs.SetInt(seasonKey, 1);
        OnSeasonPurchased?.Invoke(seasonKey);
    }

    private void HandleSeasonPurchased(string seasonKey)
    {
        if (seasonKey == Season_KEY)
            Refresh();
    }
}