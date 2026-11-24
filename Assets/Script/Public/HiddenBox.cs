using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HiddenBox : MonoBehaviour {


    [Header("Hidden Box Name")]
    public string hiddenBoxName;

    [Space(10)]
    public float hp;
    public int goldReward;


    [Space(10)]
    public GameObject rewardUI;
    public Transform canvas;

    [Header("Sound Effects")]
    public AudioClip exploEffect;
    public AudioSource audioSource;
    public GameObject exploEffectEFX;

    private void Start()
    {
        var myValue = PlayerPrefs.GetInt(hiddenBoxName);

        if (myValue == 1)
            Destroy(gameObject);

        audioSource = GetComponent<AudioSource>();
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
        PlayerPrefs.SetInt(hiddenBoxName, 1);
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



