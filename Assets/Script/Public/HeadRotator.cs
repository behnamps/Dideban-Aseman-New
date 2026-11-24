using UnityEngine;

public class HeadRotator : MonoBehaviour {

    public GameObject Head;
    public Transform helicopter;


    void Start () {
        helicopter = GameObject.Find("Enemy Select Fire").GetComponent<Transform>();
    }
	
	void Update () {
        HeadRotateToHelicopter();

    }

    void HeadRotateToHelicopter()
    {
        Head.transform.LookAt(helicopter);
        Vector3 angles = Head.transform.eulerAngles;
        angles.x = 0;
        angles.z = 0;
        Head.transform.rotation = Quaternion.Euler(angles);
    }
}
