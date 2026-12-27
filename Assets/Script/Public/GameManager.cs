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
        // تشخیص بازگشت از بازی
        var currentStatus = SecurePrefs.GetInt("BackFromTheGame");

        if (currentStatus == 2)
        {
            introPanel.SetActive(false);
            topPanel.SetActive(true);
            mainPanel.SetActive(true);
            SecurePrefs.SetInt("BackFromTheGame", 1);
            SecurePrefs.Save();

            // صبر می‌کنیم Start اسکریپت‌های منو و پنل‌ها تمام شود،
            // سپس پنجره‌ی آخرین مأموریت انتخاب‌شده را دوباره باز می‌کنیم.
            yield return null;

            MenuUIManager menuUIManager = FindFirstObjectByType<MenuUIManager>();
            if (menuUIManager != null)
                menuUIManager.RestoreLastSelectedMission();
        }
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