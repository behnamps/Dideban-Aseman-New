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
    // در صورت نبودن RoundManager فقط از این مقدار به‌عنوان پشتیبان استفاده می‌شود.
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
        // مقدار اصلی جان قلعه از ارتقای مرحله در RoundManager گرفته می‌شود.
        if (RoundManager.Instance != null)
        {
            maxHp = Mathf.Max(1f, RoundManager.Instance.BaseHp);
        }
        else
        {
            // حفظ رفتار قابل‌قبول در صحنه‌هایی که RoundManager ندارند.
            maxHp = Mathf.Max(1f, maxHp);
            Debug.LogError("Player: RoundManager instance not found. Using the Inspector fallback HP.", this);
        }

        hp = maxHp;

        if (healthBar != null)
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
        if (MissionManager.instance == null || MissionManager.instance.gameEnded)
            return;

        playerIsLoose = true;

        // پایان باخت از مسیر مرکزی MissionManager انجام می‌شود.
        MissionManager.instance.FinishMission(false);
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
