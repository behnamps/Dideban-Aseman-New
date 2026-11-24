using UnityEngine;
using UnityEngine.UI;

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


    public GameObject panel0;
    public GameObject topPanel;
    public GameObject panel1;


    private void Start()
    {

        // تشخیص بازگشت از بازی
        var currentStatus = SecurePrefs.GetInt("BackFromTheGame");

        if (currentStatus == 2)
        {
            panel0.SetActive(false);
            topPanel.SetActive(true);
            panel1.SetActive(true);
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