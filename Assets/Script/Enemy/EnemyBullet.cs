using UnityEngine;



public class EnemyBullet : MonoBehaviour
{

    enum BulletType { Missile, Bullet };

    [SerializeField]
    BulletType bulletTypewewe;

    public float myDamage;

    public int helicopter_layer;
    public int walls_layer;



    void OnCollisionEnter(Collision col)
    {

        //برخورد با پلیر
        if (col.gameObject.layer == helicopter_layer)
        {

            Player.instance.TakeDamagePlayer(myDamage);

            //تشخیص نقطه برخورد 
            ContactPoint contact = col.contacts[0];

            //نمایش و پخش صدا و افکت بر اساس نوع گلوله
            switch (bulletTypewewe)
            {
                case BulletType.Missile:
                    Player.instance.EffectHitMissile(contact.point);
                    break;
                case BulletType.Bullet:
                    Player.instance.EffectHitBullet(contact.point);
                    break;
            }

            Destroy(gameObject);
        }

        Destroy(gameObject);

    }
}
