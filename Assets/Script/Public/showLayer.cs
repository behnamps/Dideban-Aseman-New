using UnityEngine;

public class showLayer : MonoBehaviour {

    public Camera mainCamera;
    public LayerMask everythings;
    public LayerMask selectLayer;

    private void Start()
    {
        Camera.main.cullingMask = selectLayer;
    }

}
