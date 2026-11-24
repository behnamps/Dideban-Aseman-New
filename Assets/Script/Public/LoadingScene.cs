using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class LoadingScene : MonoBehaviour
{

    #region Singlton Instance GameManager
    public static LoadingScene instance;

    private void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("More than one instance of Inventory found!");
            return;
        }
        instance = this;
    }

    #endregion

    [Header("Static Load Scene")]
    public bool staticLoad;
    public string sceneName;

    [Space(20)]
    public GameObject loadingScreen;
    public Image loadingBar;

    private void Start()
    {
        if (staticLoad)
            StartCoroutine(StaticLoad());
    }

    IEnumerator StaticLoad()
    {
        yield return new WaitForSeconds(3);
            LoadNewScene(sceneName);
    }

    //لود کردن صفحات
    public void LoadNewScene(string sceneName)
    {
        StartCoroutine(LoadYourAsyncSceneByName(sceneName));
    }

    IEnumerator LoadYourAsyncSceneByName(string sceneName)
    {
        loadingScreen.SetActive(true);

        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);

        while (!operation.isDone)
        {
            float progress = Mathf.Clamp01(operation.progress / .9f);
            loadingBar.fillAmount = progress;

            yield return null;
        }
    }


    public void FastLoad(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

}