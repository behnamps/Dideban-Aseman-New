using UnityEngine;

public class Global : MonoBehaviour {



    public bool highGraphic;

    public GameObject[] helicopters;
    public GameObject globalLight;

    public Material lowMaterial;
    public Material highMaterial;

    private void Awake()
    {
        helicopters = GameObject.FindGameObjectsWithTag("helicopter");
        switch (highGraphic)
        {
            case true:

                foreach (var helicopter in helicopters)
                {
                    helicopter.GetComponent<Renderer>().material = highMaterial;
                }
                break;
            case false:

                foreach (var helicopter in helicopters)
                {
                    helicopter.GetComponent<Renderer>().material = lowMaterial;
                }

                break;
        }
    }

    void Start () {
		
	}
	

	void Update () {
		
	}
}
