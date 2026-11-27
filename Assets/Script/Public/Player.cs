using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Player : MonoBehaviour
{

    #region Singlton Instance Player
    public static Player instance;

    private void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("More than one instance of Inventory found!");
            return;
        }
        instance = this;
    }

    #endregion

    [Header("Fort Health")]
    [SerializeField] private float maxHp;


    [Space(10)]
    [Header("UI")]
    [SerializeField] private Image healthBar;


    //Sound 
    [Header("Sound Effect")]
    public AudioClip explosionFort;
    public AudioClip[] hitBulletSound;
    public AudioClip hitMissileSound;

    public AudioSource audioSource1;
    public AudioSource audioSource2;



    [Header("Effects")]
    public GameObject explosionEffectDie;
    public GameObject hitEffectBullet;
    public GameObject hitEffectMissile;
    public GameObject[] smokeEffects;


    public bool playerIsLoose = false;


    float hp;

    void Start()
    {
        hp = maxHp;
        healthBar.fillAmount = 1f;
    }


    public void TakeDamagePlayer(float amount)
    {
        if (hp <= 0f)
            return;

        hp = Mathf.Clamp(hp - amount, 0f, maxHp);

        healthBar.fillAmount = Mathf.Clamp01(hp / maxHp);

        if (hp < maxHp * 0.30f)
        {
            foreach (var smoke in smokeEffects)
            {
                smoke.SetActive(true);
            }
            healthBar.color = Color.red;
        }

        if (hp <= 0f && Victory.instance.gameActive)
        {
            PlayerDie();
        }
    }

    public void PlayerDie()
    {
        // اگر قبلاً برد ثبت شده، مرگ را نادیده بگیر
        if (MissionManager.instance.gameEnded)
            return;

        // پرچم را بالا ببر تا برد بعد از این، ثبت نشود
        MissionManager.instance.gameEnded = true;

        if (RoundManager.Instance != null)
            RoundManager.Instance.EndRound(false);

        playerIsLoose = true;
        audioSource1.loop = false;
        audioSource1.PlayOneShot(hitMissileSound);

        Refs.I.ControlFreak.SetActive(false);
        Victory.instance.gameActive = false;

        StartCoroutine(DlyLose());
    }

    //public void PlusHealth(float amount)
    //{
    //    //در زمان استفاده از بسته سلامتی بیشتر از ظرفیت سلامتی نشود
    //    if (hp + amount > maxHp)
    //    {
    //        hp = maxHp;
    //    }
    //    else
    //    {
    //        hp += amount;
    //    }
    //    healthBar.fillAmount = Map(hp, 0, maxHp, 0, 1);

    //    if (hp > maxHp * 0.30f)
    //    {
    //        if (smokeEffect.activeSelf)
    //            smokeEffect.SetActive(false);

    //        healthBar.color = Color.green;
    //    }
    //}

    public float Map(float value, float inMin, float inMax, float outMin, float outMax)
    {
        return (value - inMin) * (outMax - outMin) / (inMax - inMin) + outMin;
    }

    IEnumerator DlyLose()
    {
        yield return new WaitForSeconds(1);
        audioSource1.mute = true;
        audioSource2.mute = true;
        Time.timeScale = 0;

        if (Victory.instance != null)
            Victory.instance.ShowRoundResult(false);

        MissionManager.instance.losePanel.SetActive(true);
    }

    public void EffectHitBullet(Vector3 point)
    {
        Instantiate(hitEffectBullet, point, transform.rotation);
        int index = Random.Range(0, hitBulletSound.Length);
        audioSource2.PlayOneShot(hitBulletSound[index]);
    }

    public void EffectHitMissile(Vector3 point)
    {
        Instantiate(hitEffectMissile, point, transform.rotation);
        audioSource2.PlayOneShot(hitMissileSound);
    }

}
