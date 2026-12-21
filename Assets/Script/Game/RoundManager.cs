using System.Collections.Generic;
using UnityEngine;

// اطلاعات یک سلاح برای روشن و خاموش کردن در RoundManager
[System.Serializable]
public class WeaponSlot
{
    public string label;                // فقط برای خوانایی در Inspector (مثلاً تیربار)
    public GameObject weaponObject;     // آبجکت سلاح (اسکریپت و مدل روی همین است)
    public GameObject[] uiObjects;      // هر چند آبجکت UI که مال همین سلاح است (دکمه، مارکرها و...)
}

// مدیر دور بازی؛ روی یک آبجکت در هر صحنه‌ی بازی قرار می‌گیرد
// مقادیر پایه و تنظیمات دائمی ارتقاها را از MenuUpgradeManager می‌گیرد.
public class RoundManager : MonoBehaviour
{
    public static RoundManager Instance { get; private set; }

    [Header("فایل مرحله‌ی همین صحنه")]
    public LevelData levelData;

    [Header("سلاح‌ها (به ترتیب: 0 اتوکنون، 1 هوی‌کنون، 2 راکت لانچر، 3 هومینگ میسل)")]
    public WeaponSlot[] weapons = new WeaponSlot[DataManager.WeaponCount];

    // شماره‌ی سلاح‌های مستقل؛ هومینگ میسل (شماره 3) وابسته است.
    private static readonly int[] IndependentWeapons = { 0, 1, 2 };

    // وضعیت این دور
    private bool[] weaponActive = new bool[DataManager.WeaponCount];
    private int[] startAmmo = new int[DataManager.WeaponCount];
    private int[] remainingAmmo = new int[DataManager.WeaponCount];
    private float[] weaponDamage = new float[DataManager.WeaponCount];
    private int activePlayerProjectiles;
    private int firstWeapon = 0;
    private float damageMultiplier = 1f;
    private int baseHp = 100;

    // سکه و کشته‌های جمع‌شده‌ی این دور که هنوز ذخیره نشده‌اند
    private int roundGold;
    private int roundKills;
    private bool roundEnded;

    // نتیجه‌ی آخرین دور (برای صفحه‌ی نتیجه)
    public bool LastWon { get; private set; }
    public int LastScoreChange { get; private set; }
    public int LastGold { get; private set; }
    public int LastEnemyGold { get; private set; }
    public int LastStageGold { get; private set; }
    public int LastKills { get; private set; }
    public int LastScoreAfter { get; private set; }

    private void Awake()
    {
        Instance = this;
        SetupRound();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void SetupRound()
    {
        roundEnded = false;
        roundGold = 0;
        roundKills = 0;
        activePlayerProjectiles = 0;

        // ابتدا وجود تنظیمات مرحله و مدیر ارتقا را بررسی می‌کنیم.
        // تا قبل از معتبر شدن هر دو، وضعیت نمایشی سلاح‌های صحنه را تغییر نمی‌دهیم.
        if (levelData == null)
        {
            Debug.LogError(
                "RoundManager: LevelData is not assigned in scene '" +
                gameObject.scene.name + "'. Weapon setup was stopped.",
                this);
            return;
        }

        // تنظیمات پایه و ارتقاها فقط از مدیر اصلی منو خوانده می‌شوند.
        MenuUpgradeManager upgrades = MenuUpgradeManager.Instance;
        if (upgrades == null)
        {
            Debug.LogError(
                "RoundManager: MenuUpgradeManager.Instance is null in scene '" +
                gameObject.scene.name +
                "'. Open the game through the Hub scene.",
                this);
            return;
        }

        // حالا که ورودی‌های ضروری معتبرند، وضعیت دور را از ابتدا می‌سازیم.
        ResetWeaponState();

        PickWeapons(levelData.randomWeaponCount);
        ApplyWeaponSlots();

        float ammoMultiplier = upgrades.AmmoMultiplier;
        damageMultiplier = upgrades.DamageMultiplier;

        for (int i = 0; i < DataManager.WeaponCount; i++)
        {
            // مهمات پایه‌ی هر سلاح × ضریب ارتقای مهمات
            if (weaponActive[i])
                startAmmo[i] = Mathf.Max(0, Mathf.RoundToInt(upgrades.GetBaseAmmo(i) * ammoMultiplier));
            else
                startAmmo[i] = 0;

            remainingAmmo[i] = startAmmo[i];

            // دمیج نهایی هر سلاح از مقدار پایه‌ی مرکزی و ضریب ارتقا محاسبه می‌شود.
            weaponDamage[i] = upgrades.GetBaseDamage(i) * damageMultiplier;

            if (weaponActive[i] && weaponDamage[i] <= 0f)
                Debug.LogWarning("MenuUpgradeManager: دمیج پایه‌ی سلاح شماره‌ی " + i + " تعریف نشده است.");
        }

        // HP پایگاه از پروفایل مرکزی ارتقای سلامت
        baseHp = upgrades.BaseHp;

        // خلاصه‌ی تنظیمات دریافت‌شده برای عیب‌یابی در Console.
        string weaponReport = "";

        for (int i = 0; i < DataManager.WeaponCount; i++)
        {
            if (!weaponActive[i])
                continue;

            if (weaponReport.Length > 0)
                weaponReport += " | ";

            weaponReport +=
                "Weapon " + i +
                ": Ammo " + startAmmo[i] +
                ", Damage " + weaponDamage[i].ToString("0.###");
        }

        Debug.Log(
            "RoundManager initialized level '" + levelData.title +
            "' (scene: " + gameObject.scene.name +
            "). Active weapons: " + weaponReport +
            ". Ammo multiplier: " + ammoMultiplier.ToString("0.###") +
            ", Damage multiplier: " + damageMultiplier.ToString("0.###") +
            ", Fort HP: " + baseHp + ".",
            this);
    }

    // صفر کردن وضعیت قبلی پیش از شروع دور جدید یا هنگام خطای تنظیمات.
    private void ResetWeaponState()
    {
        for (int i = 0; i < DataManager.WeaponCount; i++)
        {
            weaponActive[i] = false;
            startAmmo[i] = 0;
            remainingAmmo[i] = 0;
            weaponDamage[i] = 0f;
        }

        damageMultiplier = 1f;
        baseHp = 100;
        firstWeapon = 0;
    }

    private void PickWeapons(int count)
    {
        count = Mathf.Clamp(count, 1, DataManager.WeaponCount);

        for (int i = 0; i < weaponActive.Length; i++)
            weaponActive[i] = false;

        List<int> pool = new List<int>();
        for (int i = 0; i < DataManager.WeaponCount; i++)
            pool.Add(i);

        firstWeapon = IndependentWeapons[Random.Range(0, IndependentWeapons.Length)];
        weaponActive[firstWeapon] = true;
        pool.Remove(firstWeapon);

        for (int n = 1; n < count; n++)
        {
            int index = Random.Range(0, pool.Count);
            weaponActive[pool[index]] = true;
            pool.RemoveAt(index);
        }
    }

    private void ApplyWeaponSlots()
    {
        if (weapons == null) return;

        for (int i = 0; i < weapons.Length && i < DataManager.WeaponCount; i++)
        {
            WeaponSlot slot = weapons[i];
            if (slot == null) continue;

            bool active = weaponActive[i];

            if (slot.weaponObject != null)
                slot.weaponObject.SetActive(active);

            if (slot.uiObjects != null)
            {
                for (int u = 0; u < slot.uiObjects.Length; u++)
                {
                    if (slot.uiObjects[u] != null)
                        slot.uiObjects[u].SetActive(active);
                }
            }
        }
    }

    // آیا این سلاح در این دور هست؟
    public bool IsWeaponActive(int weaponId)
    {
        if (weaponId < 0 || weaponId >= DataManager.WeaponCount) return false;
        return weaponActive[weaponId];
    }

    // مهمات شروع این سلاح (با ضریب ارتقا)
    public int GetStartAmmo(int weaponId)
    {
        if (weaponId < 0 || weaponId >= DataManager.WeaponCount) return 0;
        return startAmmo[weaponId];
    }

    // مهمات باقی‌مانده‌ی سلاح
    public int GetRemainingAmmo(int weaponId)
    {
        if (weaponId < 0 || weaponId >= DataManager.WeaponCount) return 0;
        return remainingAmmo[weaponId];
    }

    public int GetTotalRemainingAmmo()
    {
        int total = 0;

        for (int i = 0; i < DataManager.WeaponCount; i++)
        {
            if (weaponActive[i])
                total += remainingAmmo[i];
        }

        return total;
    }

    // مهمات را فقط برای پرتابه‌ای مصرف می‌کند که واقعاً ساخته شده است.
    // هم‌زمان پرتابه را ثبت می‌کند تا باخت تا پایان حرکت آن اعلام نشود.
    public bool TryLaunchProjectile(FireButtonType weaponType)
    {
        switch (weaponType)
        {
            case FireButtonType.AutoCannon: return TryLaunchProjectile(0);
            case FireButtonType.HeavyCannon: return TryLaunchProjectile(1);
            case FireButtonType.Rocket: return TryLaunchProjectile(2);
            case FireButtonType.HomingMissile: return TryLaunchProjectile(3);
            default: return false;
        }
    }

    private bool TryLaunchProjectile(int weaponId)
    {
        if (!IsWeaponActive(weaponId)) return false;
        if (remainingAmmo[weaponId] <= 0) return false;
        if (MissionManager.instance != null && MissionManager.instance.gameEnded) return false;
        if (Victory.instance == null || !Victory.instance.gameActive) return false;

        remainingAmmo[weaponId]--;
        activePlayerProjectiles++;
        return true;
    }

    // وقتی پرتابه به هدف خورد، به برد رسید یا منقضی شد صدا زده می‌شود.
    public void CompletePlayerProjectile()
    {
        if (activePlayerProjectiles > 0)
            activePlayerProjectiles--;

        CheckAmmoFailure();
    }

    // باخت فقط وقتی ممکن است که همه‌ی مهمات تمام شده و هیچ پرتابه‌ای در حال حرکت نباشد.
    public void CheckAmmoFailure()
    {
        if (roundEnded || GetTotalRemainingAmmo() > 0 || activePlayerProjectiles > 0) return;
        if (MissionManager.instance == null) return;
        if (MissionManager.instance.gameEnded || MissionManager.instance.AllEnemys <= 0) return;
        if (Victory.instance == null || !Victory.instance.gameActive) return;

        MissionManager.instance.FinishMission(false, true);
    }

    // دمیج نهایی یک سلاح؛ مقدار پایه و ارتقا هر دو از MenuUpgradeManager می‌آیند.
    public float GetDamage(int weaponId)
    {
        if (weaponId < 0 || weaponId >= DataManager.WeaponCount) return 0f;
        return weaponDamage[weaponId];
    }

    public float DamageMultiplier
    {
        get { return damageMultiplier; }
    }

    public int BaseHp
    {
        get { return baseHp; }
    }

    public int FirstActiveWeapon
    {
        get { return firstWeapon; }
    }

    // هر بار دشمنی نابود شد صدا بزن؛ سکه‌ی همان دشمن فقط در حافظه جمع می‌شود.
    public void AddKill(int goldValue)
    {
        if (roundEnded) return;

        roundKills++;

        if (goldValue > 0)
            roundGold += goldValue;
    }

    // در برد: امتیاز، پاداش مرحله، سکه‌ی دشمن‌ها و تعداد کشتار ثبت می‌شود.
    // در باخت واقعی: جریمه‌ی امتیاز، سکه‌ی دشمن‌ها و تعداد کشتار ثبت می‌شود.
    public void EndRound(bool won)
    {
        if (roundEnded) return;
        roundEnded = true;

        if (levelData == null) return;

        int scoreChange;
        int stageGold = 0;

        if (won)
        {
            scoreChange = levelData.winScore;
            stageGold = levelData.winGold;
            DataManager.AddScore(scoreChange);
        }
        else
        {
            scoreChange = ApplyLossScore();
        }

        LastWon = won;
        LastScoreChange = scoreChange;
        LastEnemyGold = roundGold;
        LastStageGold = stageGold;
        LastGold = LastEnemyGold + LastStageGold;
        LastKills = roundKills;
        LastScoreAfter = DataManager.Score;

        CommitPending(stageGold);
    }

    // خروج از مرحله بدون نتیجه: هیچ سکه، کشتار یا امتیازی ثبت نمی‌شود.
    public void DiscardRound()
    {
        if (roundEnded) return;

        roundEnded = true;
        roundGold = 0;
        roundKills = 0;
    }

    private int ApplyLossScore()
    {
        int before = DataManager.Score;
        DataManager.RemoveScore(levelData.loseScore);
        return DataManager.Score - before;
    }

    private void CommitPending(int extraGold)
    {
        DataManager.AddGold(extraGold + roundGold);
        DataManager.AddKills(roundKills);

        roundGold = 0;
        roundKills = 0;
    }

    // جلوگیری از اشتباه در Inspector
    private void OnValidate()
    {
        if (weapons == null || weapons.Length != DataManager.WeaponCount)
            System.Array.Resize(ref weapons, DataManager.WeaponCount);

        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] == null) weapons[i] = new WeaponSlot();
        }
    }
}