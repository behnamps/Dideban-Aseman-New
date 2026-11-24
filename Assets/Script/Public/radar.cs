using UnityEngine;

public class radar : MonoBehaviour {

    public Vector3 rotateVector;

    void Update () {
        transform.Rotate(rotateVector);
    }
}
