using TMPro;
using UnityEngine;
using UnityEngine.UI;

// این اسکریپت روی هر دکمه‌ی مأموریت قرار می‌گیرد.
public class MissionButton : MonoBehaviour
{
    [Header("اطلاعات مأموریت")]
    [Min(1)] public int missionNumber = 1;
    public string sceneName;

    [Header("نمایش دکمه")]
    public TMP_Text missionNumberTMPText;
    public Text missionNumberText;
    public GameObject lockObject;

    private Button missionButton;

    private void Awake()
    {
        missionButton = GetComponent<Button>();

        if (missionButton == null)
        {
            Debug.LogError("MissionButton: روی این آبجکت کامپوننت Button پیدا نشد.", this);
            return;
        }

        missionButton.onClick.AddListener(SelectThisMission);
    }

    private void OnEnable()
    {
        RefreshState();
    }

    private void OnDestroy()
    {
        if (missionButton != null)
            missionButton.onClick.RemoveListener(SelectThisMission);
    }

    public void RefreshState()
    {
        if (missionNumberTMPText != null)
            missionNumberTMPText.text = missionNumber.ToString();

        if (missionNumberText != null)
            missionNumberText.text = missionNumber.ToString();

        bool isUnlocked = missionNumber > 0 &&
                          missionNumber <= DataManager.HighestUnlockedMission;

        if (lockObject != null)
            lockObject.SetActive(!isUnlocked);

        if (missionButton != null)
            missionButton.interactable = isUnlocked;
    }

    private void SelectThisMission()
    {
        if (missionNumber < 1 ||
            missionNumber > DataManager.HighestUnlockedMission)
        {
            RefreshState();
            return;
        }

        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("MissionButton: نام Scene مقصد تنظیم نشده است.", this);
            return;
        }

        if (LoadingScene.instance == null)
        {
            Debug.LogError("MissionButton: LoadingScene در Hub پیدا نشد.", this);
            return;
        }

        // شماره‌ی دقیق مأموریت پیش از بارگذاری Scene ذخیره می‌شود.
        DataManager.SelectMission(missionNumber);
        missionButton.interactable = false;
        LoadingScene.instance.LoadNewScene(sceneName);
    }
}
