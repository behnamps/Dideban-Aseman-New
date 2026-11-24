//using UnityEngine;
//using UnityEngine.UI;

//public class MachinGun : MonoBehaviour {

//    public Image crosshair;
//    public GameObject cameraShoot;
//    public int enemyLayer;
//    public int probsLayer;
//    RaycastHit hit;
//    public float range;
    

//    void Start () {
//        crosshair = GameObject.Find("Crosshair").GetComponent<Image>();
//        cameraShoot = GameObject.Find("Camera");
//        range = HelicopterSelect.instance.currentHelicopter.machineGunRange;
//    }

//    void Update()
//    {
//        if (Physics.Raycast(cameraShoot.transform.position, cameraShoot.transform.forward, out hit, range))
//        {
//            if (hit.collider.gameObject.layer == enemyLayer || hit.collider.gameObject.layer == probsLayer)
//            {
//                crosshair.color = Color.red;
//                Helgun.instance.machinGunActive = true;
//            }
//            else
//            {
//                crosshair.color = Color.black;
//                Helgun.instance.machinGunActive = false;
//            }
//        }
//        else
//        {
//            crosshair.color = Color.black;
//            Helgun.instance.machinGunActive = false;
//        }
//    }
//}
