using UnityEngine;

public class RotateFin : MonoBehaviour {

    public GameObject top;
    public GameObject back;
    public Vector3 rotateVectorTop;
    public Vector3 rotateVectorBack;

    void LateUpdate () {
        top.transform.Rotate(rotateVectorTop);
        back.transform.Rotate(rotateVectorBack);
    }
}
