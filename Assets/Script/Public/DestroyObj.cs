using UnityEngine;

public class DestroyObj : MonoBehaviour {

    public float destroyTime;

	void Start () {
        Destroy(gameObject, destroyTime);
	}
	

}
