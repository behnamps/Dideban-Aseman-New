using System.Collections;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

[NoAutoStaticsCleanup]
public class GameManager : MonoBehaviour
{
    #region Singleton Instance

    public static GameManager instance;

    private void Awake()
    {
        if (instance != null)
        {
            return;
        }

        instance = this;
    }

    #endregion


    public GameObject introPanel;
    public GameObject topPanel;
    public GameObject mainPanel;


    private IEnumerator Start()
    {
        // این پنل‌ها فقط با SetActive کنترل می‌شوند؛ CanvasGroup قدیمی غیرفعال شود.
        DisableCanvasGroup(mainPanel);

        if (MenuUIManager.instance != null)
            DisableCanvasGroup(MenuUIManager.instance.missionSelectionPanel);

        // تشخیص بازگشت از بازی
        var currentStatus = SecurePrefs.GetInt("BackFromTheGame");

        if (currentStatus == 2)
        {
            introPanel.SetActive(false);
            mainPanel.SetActive(false);


            topPanel.SetActive(true);
            SecurePrefs.SetInt("BackFromTheGame", 1);
            SecurePrefs.Save();

            // صبر می‌کنیم Start اسکریپت‌های منو و پنل‌ها تمام شود،
            // سپس پنجره‌ی آخرین مأموریت انتخاب‌شده را دوباره باز می‌کنیم.
            yield return null;

            MenuUIManager menuUIManager = MenuUIManager.instance;
            if (menuUIManager != null)
                menuUIManager.RestoreLastSelectedMission();
        }
    }






    private void DisableCanvasGroup(GameObject target)
    {
        if (target == null)
            return;

        CanvasGroup canvasGroup = target.GetComponent<CanvasGroup>();

        if (canvasGroup != null)
            canvasGroup.enabled = false;
    }

    public void CloseButton(GameObject window)
    {
        window.SetActive(false);
    }

    public void ExitGame()
    {
        Application.Quit();
    }
}