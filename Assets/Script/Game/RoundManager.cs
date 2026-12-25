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

// مدیر دور بازی؛ تنظیمات نهایی شروع مرحله را فقط از SecurePrefs می‌خواند.
public class RoundManager : MonoBehaviour
{
    public static RoundManager Instance { get; private set; }

    // این کلیدها با کلیدهای ذخیره‌شده در MenuUpgradeManager یکسان هستند.
    private const string RoundAmmoKeyPrefix = "round_ammo_";
    private const string RoundDamageKeyPrefix = "round_damage_";
    private const string RoundBaseHpKey = "round_base_hp";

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

        if (levelData == null)
        {
            Debug.LogError(
                "RoundManager: LevelData is not assigned in scene '" +
                gameObject.scene.name + "'. Weapon setup was stopped.",
                this);
            return;
        }

        // ابتدا وضعیت دور و سلاح‌های تصادفی مشخص می‌شود.
        ResetWeaponState();
        PickWeapons(levelData.randomWeaponCount);

        // تمام مقادیر ذخیره‌شده پیش از تغییر وضعیت نمایشی سلاح‌ها بررسی و خوانده می‌شوند.
        if (!LoadRoundSettings())
            return;

        ApplyWeaponSlots();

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
            ". Fort HP: " + baseHp + ".",
            this);
    }

    // مقادیر نهایی هر سلاح و HP پایگاه فقط یک بار در شروع مرحله خوانده می‌شوند.
    private bool LoadRoundSettings()
    {
        bool hasAllSettings = SecurePrefs.HasKey(RoundBaseHpKey);

        for (int i = 0; i < DataManager.WeaponCount; i++)
        {
            if (!SecurePrefs.HasKey(RoundAmmoKeyPrefix + i) ||
                !SecurePrefs.HasKey(RoundDamageKeyPrefix + i))
            {
                hasAllSettings = false;
            }
        }

        if (!hasAllSettings)
        {
            Debug.LogError(
                "RoundManager: Round settings are missing in SecurePrefs. " +
                "Open the Hub scene once so MenuUpgradeManager can initialize them.",
                this);
            return false;
        }

        for (int i = 0; i < DataManager.WeaponCount; i++)
        {
            int savedAmmo = Mathf.Max(0, SecurePrefs.GetInt(RoundAmmoKeyPrefix + i, 0));
            startAmmo[i] = weaponActive[i] ? savedAmmo : 0;
            remainingAmmo[i] = startAmmo[i];
            weaponDamage[i] = Mathf.Max(0f, SecurePrefs.GetFloat(RoundDamageKeyPrefix + i, 0f));

            if (weaponActive[i] && weaponDamage[i] <= 0f)
                Debug.LogWarning("RoundManager: دمیج ذخیره‌شده‌ی سلاح شماره‌ی " + i + " صفر یا تعریف‌نشده است.", this);
        }

        baseHp = Mathf.Max(1, SecurePrefs.GetInt(RoundBaseHpKey, 100));
        return true;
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

    // مهمات شروع این سلاح (مقدار نهایی خوانده‌شده از SecurePrefs)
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

        // هشدار را همان لحظه‌ای نشان بده که آخرین مهمات مصرف شد.
        // برای اعلام شکست نهایی، همچنان منتظر پرتابه‌های در حال پرواز می‌مانیم.
        if (GetTotalRemainingAmmo() == 0 && MissionManager.instance != null)
            MissionManager.instance.ShowNoAmmoWarning();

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

    // دمیج نهایی هر سلاح از مقدار ذخیره‌شده در ابتدای مرحله خوانده شده است.
    public float GetDamage(int weaponId)
    {
        if (weaponId < 0 || weaponId >= DataManager.WeaponCount) return 0f;
        return weaponDamage[weaponId];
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