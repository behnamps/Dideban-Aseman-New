using UnityEngine;

public class CheckTimeScale : MonoBehaviour {

    private void Awake()
    {
        if (Time.timeScale == 0)
        {
            Time.timeScale = 1;
        }
    }
}
