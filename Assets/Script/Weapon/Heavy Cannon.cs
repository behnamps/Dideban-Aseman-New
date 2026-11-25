using UnityEngine;
using UnityEngine.UI;

public class HeavyCannon : MonoBehaviour
{
    [Header("Heavy Cannon - 30mm")]
    private float damage;
    public float fireRate;
    public float spreadAngle;
    public float range;
    public float bulletSpeed;

    [Header("Pool")]
    [SerializeField] private string bulletPoolKey;

    [Header("Aim")]
    public GameObject aimRayTransform; // Ray Point
    public LayerMask aimLayers = ~0;

    [Header("Fire Points")]
    public GameObject firePoint;      // مسلسل سمت چپ


    [Header("UI")]
    [SerializeField] private Text weaponAmmoText;

    [Header("Cross Hair")]
    [SerializeField, Range(0f, 1f)] private float crossHairKick = 0.2f;

    [Space(5)]
    [Header("Recoil Weapon")]
    // فایل تنظیمات ریکویل این سلاح (در اینسپکتور وصل می‌شود)
    public RecoilProfile recoilProfile;

    private float fireTimer;
    private InputManager input;

    private void Start()
    {
        damage = RoundManager.Instance.GetDamage(1);
        input = InputManager.instance;

        UpdateAmmoUI();
    }

    private void Update()
    {
        fireTimer += Time.deltaTime;

        bool wantsToFire =
            InputManager.instance != null && input.key_M || input.IsFireButtonPressed(FireButtonType.HeavyCannon);

        if (wantsToFire && fireTimer >= fireRate && RoundManager.Instance.GetRemainingAmmo(1) > 0)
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

        // شلیک مسلسل سمت چپ
        if (RoundManager.Instance.GetRemainingAmmo(1) > 0 && firePoint != null)
        {
            leftFired = FireBullet(firePoint, aimPoint);

        }

        // اگر هیچ گلوله‌ای شلیک نشد
        if (!leftFired)
            return;

        UpdateAmmoUI();

        if (DroneAudio.instance != null)
            DroneAudio.instance.c40ShootShoot();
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

        if (!RoundManager.Instance.TryLaunchProjectile(FireButtonType.HeavyCannon))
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
            weaponAmmoText.text = RoundManager.Instance.GetRemainingAmmo(1).ToString();
    }

}