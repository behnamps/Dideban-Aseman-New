using UnityEngine;

public class ShowGUISpeed : MonoBehaviour {

    private Rigidbody rig;
    private float speed;

    void Start()
    {
        rig = GetComponent<Rigidbody>();
    }

    void FixedUpdate() {
		speed = rig.linearVelocity.magnitude;
    }

    void OnGUI()
    {
        GUI.Box(new Rect(10, 10, 100, 90), "Measurements");

        GUI.Label(new Rect(20, 40, 80, 20), speed + "m/s");
    }
}
