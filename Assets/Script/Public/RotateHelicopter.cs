using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RotateHelicopter : MonoBehaviour
{

    public float rotateSpeed;
    public GameObject foundation;
    float orginalY;
    public bool activeRotate;
    public bool fundationRotate = false;

    private void OnMouseDrag()
    {
        if (activeRotate)
        {
            float rotX = Input.GetAxis("Mouse X") * rotateSpeed * Mathf.Deg2Rad;
            foundation.transform.RotateAround(foundation.transform.position,Vector3.down,rotX);
        }

    }

    private void Update()
    {
        if (fundationRotate)
        {
            foundation.transform.localRotation = Quaternion.RotateTowards(foundation.transform.localRotation, Quaternion.Euler(0f, 0f, 0f), 30 * Time.deltaTime);
        }
    }
}
