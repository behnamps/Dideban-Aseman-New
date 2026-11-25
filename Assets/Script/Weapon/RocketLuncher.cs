using UnityEngine;
using UnityEngine.UI;

public class RocketLuncher : MonoBehaviour
{
    [Header("Rocket Luncher")]
    private float damage;
    public float fireRate;
    public float range;
    public float rocketSpeed = 50f;

    [Header("Pool")]
    [SerializeField] private string rocketPoolKey = "rocket";

    [Header("Aim")]
    public GameObject aimRayTransform; // rayPoint
    public LayerMask aimLayers = ~0;

    [Header("Fire Points")]
    public Transform leftFirePoint;
    public Transform rightFirePoint;

    [Header("UI")]
    [SerializeField] private Text weaponAmmoText;

    [Header("Cross Hair")]
    [SerializeField, Range(0f, 1f)] private float crossHairKick = 0.4f;


    [Space(5)]
    [Header("Recoil Weapon")]
    // فایل تنظیمات ریکویل این سلاح (در اینسپکتور وصل می‌شود)
    public RecoilProfile recoilProfile;

    private float fireTimer;
    private bool nextShotFromLeft = true;

    private InputManager input;
    private void Start()
    {
        damage = RoundManager.Instance.GetDamage(2);
        input = InputManager.instance;
        UpdateAmmoUI();
    }

    private void Update()
    {
        fireTimer += Time.deltaTime;

        bool wantsToFire = InputManager.instance != null && InputManager.instance.key_P || input.IsFireButtonPressed(FireButtonType.Rocket);

        if (wantsToFire && fireTimer >= fireRate && RoundManager.Instance.GetRemainingAmmo(2) > 0)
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

        // اگر شلیک ناموفق بود مهمات مصرف نمی‌شود
        if (!FireRocket())
            return;

        UpdateAmmoUI();

        // شلیک بعدی از سمت مخالف
        nextShotFromLeft = !nextShotFromLeft;

        if (DroneAudio.instance != null)
            DroneAudio.instance.missileShoot();
    }

    private bool FireRocket()
    {
        if (PM.instance == null ||
            aimRayTransform == null ||
            leftFirePoint == null ||
            rightFirePoint == null)
        {
            return false;
        }

        Transform firePoint = nextShotFromLeft ? leftFirePoint : rightFirePoint;

        bool aimHitSurface = GetTargetPoint(out Vector3 targetPoint);

        Vector3 direction = targetPoint - firePoint.position;

        if (direction.sqrMagnitude < 0.001f)
            direction = firePoint.forward;

        direction.Normalize();

        GameObject rocketObject = PM.instance.Get(
            rocketPoolKey, firePoint.position, Quaternion.LookRotation(direction));

        if (rocketObject == null)
            return false;

        Rocket rocket = rocketObject.GetComponent<Rocket>();

        if (rocket == null)
        {
            Debug.LogError("Pool prefab '" + rocketPoolKey + "' needs Rocket component!", rocketObject);
            rocketObject.SetActive(false);
            return false;
        }

        if (!RoundManager.Instance.TryLaunchProjectile(FireButtonType.Rocket))
        {
            rocketObject.SetActive(false);
            return false;
        }

        rocket.Initialize(damage, rocketSpeed, range, direction, aimHitSurface, targetPoint);
        return true;
    }

    // خروجی true یعنی نشونه‌گیری به سطحی خورده است
    private bool GetTargetPoint(out Vector3 point)
    {
        Transform aim = aimRayTransform.transform;

        if (Physics.Raycast(aim.position, aim.forward, out RaycastHit hit,
            range, aimLayers, QueryTriggerInteraction.Ignore))
        {
            point = hit.point;
            return true;
        }

        // اگر چیزی در مسیر دوربین نبود
        point = aim.position + aim.forward * range;
        return false;
    }

    private void UpdateAmmoUI()
    {
        if (weaponAmmoText != null)
            weaponAmmoText.text = RoundManager.Instance.GetRemainingAmmo(2).ToString();
    }
}