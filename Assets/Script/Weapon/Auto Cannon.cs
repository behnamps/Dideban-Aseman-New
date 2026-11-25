using UnityEngine;
using UnityEngine.UI;

public class AutoCannon : MonoBehaviour
{
    [Header("Auto Cannon - 30mm")]
    private float damage;
    public float fireRate;
    public float spreadAngle;
    public float range;
    public float bulletSpeed;

    [Header("Pool")]
    [SerializeField] private string bulletPoolKey = "ac-bullet";

    [Header("Aim")]
    public GameObject aimRayTransform; // Ray Point
    public LayerMask aimLayers = ~0;

    [Header("Fire Points")]
    public GameObject firePoint;      // مسلسل سمت چپ
    public GameObject rightFirePoint; // مسلسل سمت راست

    [Header("Stage")]
    public int currentStage = 1;
    [SerializeField] private int secondGunUnlockStage = 2;

    [Header("UI")]
    [SerializeField] private Text weaponAmmoText;

    [Header("Cross Hair")]
    [SerializeField, Range(0f, 1f)] private float crossHairKick = 0.2f;

    [Header("Recoil Weapon")]
    // فایل تنظیمات ریکویل این سلاح (در اینسپکتور وصل می‌شود)
    public RecoilProfile recoilProfile;

    private float fireTimer;
    private InputManager input;



    private void Start()
    {
        damage = RoundManager.Instance.GetDamage(0);
        input = InputManager.instance;

        UpdateAmmoUI();
    }

    private void Update()
    {
        fireTimer += Time.deltaTime;

        bool wantsToFire =
            InputManager.instance != null && input.key_M || input.IsFireButtonPressed(FireButtonType.AutoCannon);

        if (wantsToFire && fireTimer >= fireRate && RoundManager.Instance.GetRemainingAmmo(0) > 0)
        {
            // فقط بعد از شلیک واقعی، کراس‌هیر باز می‌شه
            if (CrossHairUI.Instance != null)
                CrossHairUI.Instance.Kick(crossHairKick);

            // ... داخل تابعی که شلیک انجام می‌دهد، بعد از ساخت گلوله:
            CameraRecoilSystem.Instance.Fire(recoilProfile);
            Shoot();
        }

        
    }

    private void Shoot()
    {
        fireTimer = 0f;

        if (aimRayTransform == null)
            return;

        Vector3 aimPoint = GetAimPoint();

        bool leftFired = false;
        bool rightFired = false;

        // شلیک مسلسل سمت چپ
        if (RoundManager.Instance.GetRemainingAmmo(0) > 0 && firePoint != null)
        {
            leftFired = FireBullet(firePoint, aimPoint);

        }

        // از مرحله دوم، شلیک مسلسل سمت راست
        if (currentStage >= secondGunUnlockStage &&
            RoundManager.Instance.GetRemainingAmmo(0) > 0 &&
            rightFirePoint != null)
        {
            rightFired = FireBullet(rightFirePoint, aimPoint);

        }

        // اگر هیچ گلوله‌ای شلیک نشد
        if (!leftFired && !rightFired)
            return;

        UpdateAmmoUI();

        if (DroneAudio.instance != null)
            DroneAudio.instance.c30Shoot();
    }
    private bool FireBullet(GameObject muzzle, Vector3 aimPoint)
    {
        if (PM.instance == null || muzzle == null)
            return false;

        if (range <= 0f || bulletSpeed <= 0f)
            return false;

        Transform muzzleTransform = muzzle.transform;

        Vector3 toAim = aimPoint - muzzleTransform.position;

        if (toAim.sqrMagnitude < 0.000001f)
            return false;

        Quaternion baseRotation = Quaternion.LookRotation(toAim);

        // جهت لوله به سمت هدف
        muzzleTransform.rotation = baseRotation;

        // پراکندگی تصادفی گلوله
        Vector2 spread =
            Random.insideUnitCircle * Mathf.Max(0f, spreadAngle);

        Quaternion bulletRotation =
            baseRotation * Quaternion.Euler(
                spread.y,
                spread.x,
                0f
            );

        // گرفتن گلوله از Object Pool
        GameObject bulletObject = PM.instance.Get(
            bulletPoolKey,
            muzzleTransform.position,
            bulletRotation
        );

        if (bulletObject == null)
            return false;

        AcBullet bullet = bulletObject.GetComponent<AcBullet>();

        if (bullet == null)
        {
            Debug.LogError(
                "Pool prefab '" + bulletPoolKey +
                "' needs AcBullet component!",
                bulletObject
            );

            bulletObject.SetActive(false);
            return false;
        }

        if (!RoundManager.Instance.TryLaunchProjectile(FireButtonType.AutoCannon))
        {
            bulletObject.SetActive(false);
            return false;
        }

        bullet.Initialize(
            damage,
            bulletSpeed,
            range,
            bulletRotation * Vector3.forward
        );

        return true;
    }

    private Vector3 GetAimPoint()
    {
        Transform aim = aimRayTransform.transform;

        if (Physics.Raycast(
            aim.position,
            aim.forward,
            out RaycastHit hit,
            range,
            aimLayers,
            QueryTriggerInteraction.Ignore))
        {
            return hit.point;
        }

        return aim.position + aim.forward * range;
    }

    private void UpdateAmmoUI()
    {
        if (weaponAmmoText != null)
            weaponAmmoText.text = RoundManager.Instance.GetRemainingAmmo(0).ToString();
    }

    // برای تغییر مرحله از طریق Level Manager
    public void SetStage(int stage)
    {
        currentStage = Mathf.Max(1, stage);
    }
}