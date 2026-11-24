using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BuyProcessEffect : MonoBehaviour {

    #region Singlton Instance GameManager
    public static BuyProcessEffect instance;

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


    [SerializeField] private AudioSource audioSource;

    [SerializeField] private AudioClip closeAudioEffect;
    [SerializeField] private AudioClip mainPanelEffect;
    [SerializeField] private AudioClip subMainPanelEffect;


    public void CloseEffectAudio()
    {
        audioSource.PlayOneShot(closeAudioEffect);
    }
    public void MainPanelEffectAudio()
    {
        audioSource.PlayOneShot(mainPanelEffect);
    }
    public void SubMainPanelEffectAudio()
    {
        audioSource.PlayOneShot(subMainPanelEffect);
    }

}
