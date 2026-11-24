using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SmoothFollow : MonoBehaviour
{

    public Transform cameraTarget;
    public Transform cameraLook;
    public float speed = 10.0f;
    public Vector3 dist;

    public float rotationSpeed = 3f;
    Quaternion rotation;
    Quaternion newRot;

    private void Update()
    {
        Vector3 dpos = cameraTarget.position + dist;
        Vector3 spos = Vector3.Lerp(transform.position, dpos, speed * Time.deltaTime);
        transform.position = spos;

        transform.rotation = Quaternion.Lerp(transform.rotation, cameraTarget.rotation, Time.deltaTime * rotationSpeed);

    }

}
