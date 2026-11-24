using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyWeaponType2 : MonoBehaviour
{

    public EnemyType enemyType;

    public GameObject bullet;
    public float bulletSpeed;
    public float distanceRange;
    public float fireRate;

    private Enemy myDamageread;
    private NewLoader newLoader;

    private void Start()
    {

        var data = NewLoader.i.GetData(enemyType);
        if (data == null) return;

        //InstansValues
        distanceRange = data.Range;
        bulletSpeed = data.Bullet_Speed;
        fireRate = data.Fire_Rate;

        myDamageread = GetComponentInParent<Enemy>();

        StartCoroutine(fire());
    }

    IEnumerator fire()
    {
        yield return new WaitForSeconds(fireRate);
        //     Check Distance
        //بازی به اتمام رسیده بود تیر شلیک نشود
        if (Refs.I.PTPoint != null && Victory.instance.gameActive == true)
        {
            if (Vector3.Distance(transform.position, Refs.I.PTPoint.position) < distanceRange)
            {
                transform.LookAt(Refs.I.PTPoint);
                GameObject myBullet = Instantiate(bullet, transform.position, transform.rotation) as GameObject;
                myBullet.GetComponent<EnemyBullet>().myDamage = myDamageread.damage;
                myBullet.GetComponent<Rigidbody>().linearVelocity = transform.transform.forward * bulletSpeed;
            }
            StartCoroutine(fire());
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, distanceRange);
    }

}
