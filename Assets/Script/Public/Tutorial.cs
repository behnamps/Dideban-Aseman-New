using UnityEngine;
using System.Collections;
using UnityEngine.UI;

public class Tutorial : MonoBehaviour {

    public Sprite tutorial1, tutorial2, tutorial3, tutorial4, tutorial5;
    public GameObject tutorialPanel;
    public GameObject CF;
    int countTutorial = 0;

    void Start () {
		if(PlayerPrefs.GetInt("tutorial") == 0)
        {
            StartCoroutine(StopTime());
        }
        else if(PlayerPrefs.GetInt("tutorial") == 1)
        {
            Destroy(tutorialPanel);
        }
	}

    IEnumerator StopTime()
    {
        yield return new WaitForSeconds(0.5f);
        tutorialPanel.SetActive(true);
        tutorialPanel.GetComponent<Image>().sprite = tutorial1;
        CF.SetActive(false);
        Time.timeScale = 0;
    }

    //کلید اتمام آموزش
    public void ComplateTutorial()
    {
        countTutorial++;
        switch (countTutorial)
        {
            case 1:
                tutorialPanel.GetComponent<Image>().sprite = tutorial2;
                break;
            case 2:
                tutorialPanel.GetComponent<Image>().sprite = tutorial3;
                break;
            case 3:
                tutorialPanel.GetComponent<Image>().sprite = tutorial4;
                break;
            case 4:
                tutorialPanel.GetComponent<Image>().sprite = tutorial5;
                break;
            case 5:
                Time.timeScale = 1;
                PlayerPrefs.SetInt("tutorial", 1);
                Destroy(tutorialPanel);
                CF.SetActive(true);
                break;

        }


    }
}
