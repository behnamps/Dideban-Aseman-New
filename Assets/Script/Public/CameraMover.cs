using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraMover : MonoBehaviour {


    #region Singlton Instance CameraMover
    public static CameraMover instance;

    private void Awake()
    {
        if (instance != null)
        {
            return;
        }
        instance = this;
    }

    #endregion

    public Transform point;
    public float recoilRecoveryRate;
    public int nums;



    // Update is called once per frame
    void Update()
    {

        CameraSwitch(point);

    }

    public void CameraSwitch(Transform point)
    {
        transform.position = Vector3.Lerp(this.transform.position, point.transform.position, recoilRecoveryRate * Time.deltaTime);
        transform.rotation = Quaternion.Lerp(this.transform.rotation, point.transform.rotation, recoilRecoveryRate * Time.deltaTime);
    }


}
