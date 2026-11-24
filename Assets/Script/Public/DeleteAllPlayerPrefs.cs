using UnityEngine;

public class DeleteAllPlayerPrefs : MonoBehaviour {

    public bool Active;

	void Awake () {
        //PlayerPrefs.SetInt("MissionStarm0", 2);
        //PlayerPrefs.SetInt("MissionStarm1", 3);
        //PlayerPrefs.SetInt("MissionStarm2", 1);
        //PlayerPrefs.SetInt("MissionStarm3", 1);

        if (Active) {
            PlayerPrefs.DeleteAll();
        }

	}

}
