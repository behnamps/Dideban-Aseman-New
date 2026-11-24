using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Victory : MonoBehaviour {

    #region Singlton Instance MissionManager
    public static Victory instance;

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

    //به دلیل زیاد شدن توابع بخش پیروزی اسکریپت جدا برای این پنل نوشته شده است

    public AudioClip victorClip;
    public AudioSource audiosource;
    public bool gameActive = true;

    public void ShowVictory()
    {
        audiosource.loop = false;
        audiosource.Stop();
        audiosource.PlayOneShot(victorClip);

        gameActive = false;
    }

    public void GameStatus(bool status)
    {
        gameActive = status;
        MissionManager.instance.controllFreack.SetActive(status);
    }

}
