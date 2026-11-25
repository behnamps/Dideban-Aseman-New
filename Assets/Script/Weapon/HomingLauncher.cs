using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HomingLauncher : MonoBehaviour
{
    [Header("Launcher")]
    public float fireRate = 2f;
    public int magazineSize;

    [Header("Missile Settings")]
    public HomingMissile.Settings missileSettings = new HomingMissile.Settings();

    [Header("Targeting")]
    [Tooltip("How many targets can be locked at once")]
    public int maxTargets = 3;
    [Tooltip("Missiles fired at each locked target")]
    public int missilesPerTarget = 1;
    public float targetRange = 300f;
    [Tooltip("Half-angle of the lock cone in degrees")]
    public float lockAngle = 35f;
    public float scanInterval = 0.3f;

    [Header("Salvo")]
    [Tooltip("Delay between each missile in a volley")]
    public float delayBetweenMissiles = 0.15f;

    [Header("Pool")]
    [SerializeField] private string missilePoolKey = "homing-missile";

    [Header("Aim")]
    public GameObject aimRayTransform; // دوربین یا rayPoint

    [Header("Fire Points")]
    public Transform[] firePoints;

    [Header("UI")]
    [SerializeField] private Image[] targetMarkers; // به تعداد maxTargets
    [SerializeField] private Text weaponAmmoText;

    [Header("Cross Hair")]
    [SerializeField, Range(0f, 1f)] private float crossHairKick = 0.6f;

    [Header("Recoil Weapon")]
    // فایل تنظیمات ریکویل این سلاح (در اینسپکتور وصل می‌شود)
    public RecoilProfile recoilProfile;

    private readonly List<Enemy> lockedTargets = new List<Enemy>();
    private float fireTimer;
    private float scanTimer;
    private bool isFiring;
    private Camera cam;

    private InputManager input;

    private void Start()
    {
        cam = Camera.main;
        missileSettings.damage = RoundManager.Instance.GetDamage(3);
        magazineSize = RoundManager.Instance.GetStartAmmo(3);
        input = InputManager.instance;

        UpdateAmmoUI();
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        fireTimer += dt;
        scanTimer -= dt;

        if (scanTimer <= 0f)
        {
            scanTimer = scanInterval;
            UpdateTargets();
        }

        UpdateMarkers();

        bool wantsToFire = InputManager.instance != null && InputManager.instance.key_U || input.IsFireButtonPressed(FireButtonType.HomingMissile);

        if (wantsToFire &&
            !isFiring &&
            fireTimer >= fireRate &&
            RoundManager.Instance.GetRemainingAmmo(3) > 0 &&
            lockedTargets.Count > 0)
        {
            StartCoroutine(ShootSalvo());
        }
    }

    // نزدیک‌ترین دشمن‌های داخل مخروط دید را تا سقف maxTargets قفل می‌کند
    private void UpdateTargets()
    {
        lockedTargets.Clear();

        if (aimRayTransform == null)
            return;

        Transform aim = aimRayTransform.transform;
        List<Enemy> all = EnemyRegistry.All;

        for (int n = 0; n < maxTargets; n++)
        {
            Enemy best = null;
            float bestSqr = targetRange * targetRange;

            for (int i = 0; i < all.Count; i++)
            {
                Enemy e = all[i];

                if (!IsAlive(e) || lockedTargets.Contains(e))
                    continue;

                Vector3 toEnemy = e.transform.position - aim.position;
                float sqr = toEnemy.sqrMagnitude;

                if (sqr >= bestSqr)
                    continue;

                if (Vector3.Angle(toEnemy, aim.forward) > lockAngle)
                    continue;

                best = e;
                bestSqr = sqr;
            }

            if (best == null)
                break;

            lockedTargets.Add(best);
        }
    }

    // شلیک پله‌ای: موشک‌ها یکی‌یکی و با فاصله‌ی زمانی شلیک می‌شوند
    private IEnumerator ShootSalvo()
    {
        isFiring = true;
        fireTimer = 0f;

        // فقط بعد از شلیک واقعی، کراس‌هیر باز می‌شه
        if (CrossHairUI.Instance != null)
            CrossHairUI.Instance.Kick(crossHairKick);

        // ... داخل تابعی که شلیک انجام می‌دهد، بعد از ساخت گلوله:
        CameraRecoilSystem.Instance.Fire(recoilProfile);

        // هدف‌ها همین لحظه کپی می‌شوند تا اگر وسط رگبار قفل عوض شد، به هم نریزد
        List<Enemy> targets = new List<Enemy>(lockedTargets);

        int total = targets.Count * missilesPerTarget;
        WaitForSeconds wait = new WaitForSeconds(delayBetweenMissiles);

        for (int i = 0; i < total && RoundManager.Instance.GetRemainingAmmo(3) > 0; i++)
        {
            Enemy target = targets[i % targets.Count];
            Transform firePoint = firePoints[i % firePoints.Length];

            if (IsAlive(target) && FireMissile(firePoint, target))
            {
                UpdateAmmoUI();

                // هر موشک صدای مخصوص خودش را دارد
                if (DroneAudio.instance != null)
                    DroneAudio.instance.HmShoot();

                yield return wait;
            }
        }

        isFiring = false;
    }

    private bool FireMissile(Transform firePoint, Enemy target)
    {
        if (PM.instance == null || firePoint == null)
            return false;

        GameObject missileObject = PM.instance.Get(
            missilePoolKey, firePoint.position, firePoint.rotation);

        if (missileObject == null)
            return false;

        HomingMissile missile = missileObject.GetComponent<HomingMissile>();

        if (missile == null)
        {
            Debug.LogError("Pool prefab '" + missilePoolKey + "' needs HomingMissile component!", missileObject);
            missileObject.SetActive(false);
            return false;
        }

        if (!RoundManager.Instance.TryLaunchProjectile(FireButtonType.HomingMissile))
        {
            missileObject.SetActive(false);
            return false;
        }

        missile.Initialize(missileSettings, target, firePoint.forward);
        return true;
    }

    private void UpdateMarkers()
    {
        if (cam == null)
            return;

        for (int i = 0; i < targetMarkers.Length; i++)
        {
            Image marker = targetMarkers[i];

            if (marker == null)
                continue;

            bool show = false;

            if (i < lockedTargets.Count && IsAlive(lockedTargets[i]))
            {
                Vector3 screenPos = cam.WorldToScreenPoint(lockedTargets[i].transform.position);

                // اگر هدف پشت دوربین باشد، نشانگر نمایش داده نمی‌شود
                if (screenPos.z > 0f)
                {
                    marker.transform.position = screenPos;
                    show = true;
                }
            }

            marker.enabled = show;
        }
    }

    private static bool IsAlive(Enemy enemy)
    {
        return enemy != null && enemy.gameObject.activeInHierarchy;
    }

    private void UpdateAmmoUI()
    {
        if (weaponAmmoText != null)
            weaponAmmoText.text = RoundManager.Instance.GetRemainingAmmo(3).ToString();
    }
}