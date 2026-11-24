using UnityEngine;
using UnityEngine.UI;

public class DestroyProbs : MonoBehaviour
{

    [Space(10)]
    //به صورت سراسرس 5 است سلامتی ساختمان ها
    float hp = 5f;
    public int goldReward;


    [Space(10)]
    public GameObject rewardUI;
    public Transform canvas;

    [Header("Sound Effects")]
    public AudioClip exploEffect;
    public AudioSource audioSource;
    public GameObject exploEffectEFX;

    public bool deadEnemy = true;

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
        canvas = GameObject.Find("Canvas").GetComponent<Transform>();
    }

    public void TakeDamage(float amount)
    {
        hp -= amount;

        if (hp <= 0f)
        {
            Die();
        }
    }

    public void Die()
    {
        if (deadEnemy)
        {
            //برای اینکه یک بار درخواست اجرا شود نه 2 بار 
            deadEnemy = false;

            DroneAudio.instance.Explosion1Sound();


            //گیم آبجکت نباید حذف شود تا صدای نابودی به درستی پخش شود 
            Destroy(gameObject);

            //ایجاد افکت انفجار
            Instantiate(exploEffectEFX, transform.position, transform.rotation);

            if (goldReward > 0)
            {
                //سکه جایزه این دشمن اضافه میشود به طلای اصلی 
                GoldManager.instance.SetReward(goldReward);
                //GameObject myTextGameObject = Instantiate(rewardUI) as GameObject;
                //myTextGameObject.transform.SetParent(canvas.transform);
                //myTextGameObject.GetComponent<ShowReward>().rewardText.text = goldReward.ToString();
            }

        }
    }

}
