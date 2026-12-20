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


    private void Start()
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