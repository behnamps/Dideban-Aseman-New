using UnityEngine;

public class ShowUpdates : MonoBehaviour {

    public GameObject panelShowUpdates;
    int u2;
    public GameObject instagramButton;


	void Start () {
        u2 = PlayerPrefs.GetInt("u2");
        var instagram = SecurePrefs.GetInt("instagram");

        if (u2 == 0)
        {
            panelShowUpdates.SetActive(true);
            PlayerPrefs.SetInt("u2", 1);
        }

        if(instagram == 1)
        {
            Destroy(instagramButton);
        }

	}

    public void InstagramAction()
    {
        SecurePrefs.SetInt("instagram", 1);
        DiamondManager.instance.PlusDiamond(2);
        Application.OpenURL("instagram://user?username=behnamgames");
        Destroy(instagramButton);

    }
}
