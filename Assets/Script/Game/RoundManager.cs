using System.Collections;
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
// پیشنهاد: یک بار پرش کن و Prefab کن، بعد در هر صحنه فقط LevelData را عوض کن
//
// کارهایش:
//   1) شروع دور: انتخاب تصادفی سلاح‌ها، خاموش کردن سلاح‌های انتخاب‌نشده،
//      حساب مهمات، ضریب دمیج و HP پایگاه
//   2) وسط دور: جمع کردن سکه و تعداد کشته‌ها در حافظه (بدون ذخیره)
//   3) پایان دور: ثبت برد یا باخت (امتیاز و سکه) و ذخیره
//
// اسکریپت‌های سلاح مقدارهایشان را در Start از همین‌جا می‌خوانند (نه در Awake)
public class RoundManager : MonoBehaviour
{
    // دسترسی ساده از بقیه‌ی اسکریپت‌های همین صحنه
    public static RoundManager Instance { get; private set; }

    [Header("فایل مرحله‌ی همین صحنه")]
    public LevelData levelData;

    [Header("پروفایل‌های ارتقا (همان سه فایل ثابت پروژه)")]
    public UpgradeData damageUpgrade;    // ضریب دمیج همه‌ی سلاح‌ها
    public UpgradeData ammoUpgrade;      // ضریب مهمات همه‌ی سلاح‌ها
    public UpgradeData healthUpgrade;    // HP پایگاه

    [Header("مهمات پایه‌ی هر دور (قبل از ارتقا)")]
    [Tooltip("به ترتیب شماره‌ی سلاح: 0 اتوکنون، 1 هوی‌کنون، 2 راکت لانچر، 3 هومینگ میسل")]
    public int[] baseAmmo = new int[DataManager.WeaponCount] { 200, 10, 5, 4 };

    [Header("بررسی باخت پس از آخرین شلیک")]
    [Min(0f)] public float ammoFailureCheckDelay = 2f; // فرصت برخورد آخرین گلوله یا موشک

    [Header("دمیج پایه‌ی هر سلاح (قبل از ارتقا)")]
    [Tooltip("به ترتیب شماره‌ی سلاح (0 اتوکنون، 1 هوی‌کنون، 2 راکت لانچر، 3 هومینگ میسل)؛ مقدار فعلی Inspector هر سلاح را اینجا بنویس")]
    public float[] baseDamage = new float[DataManager.WeaponCount];

    [Header("پایگاه")]
    public int baseHpFallback = 100;     // اگر پروفایل سلامت خالی بود، این HP استفاده می‌شود

    [Header("سلاح‌ها (به ترتیب شماره‌ی سلاح: اتوکنون، هوی‌کنون، راکت لانچر، هومینگ میسل)")]
    public WeaponSlot[] weapons = new WeaponSlot[DataManager.WeaponCount];

    // شماره‌ی سلاح‌های مستقل (می‌توانند تنها بیایند): اتوکنون 0، هوی‌کنون 1، راکت لانچر 2
    // هومینگ میسل (شماره 3) وابسته است و هیچ‌وقت تنها نمی‌آید
    private static readonly int[] IndependentWeapons = { 0, 1, 2 };

    // وضعیت این دور
    private bool[] weaponActive = new bool[DataManager.WeaponCount];
    private int[] startAmmo = new int[DataManager.WeaponCount];
    private int[] remainingAmmo = new int[DataManager.WeaponCount];
    private Coroutine ammoFailureCheckRoutine;
    private int firstWeapon = 0;
    private float damageMultiplier = 1f;
    private int baseHp = 100;

    // سکه و کشته‌های جمع‌شده‌ی این دور که هنوز ذخیره نشده‌اند
    private int roundGold;
    private int roundKills;
    private bool roundEnded;

    // نتیجه‌ی آخرین دور (برای صفحه‌ی نتیجه)
    public bool LastWon { get; private set; }
    public int LastScoreChange { get; private set; }   // مثبت در برد، منفی در باخت
    public int LastGold { get; private set; }          // کل سکه‌ی این دور (برد + دشمن‌ها)
    public int LastKills { get; private set; }

    // ------------------------------------------------------------
    // شروع دور
    // ------------------------------------------------------------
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

        if (levelData == null)
        {
            Debug.LogError("RoundManager: فایل levelData خالی است.");
            return;
        }

        PickWeapons(levelData.randomWeaponCount);
        ApplyWeaponSlots();

        // ضریب ارتقای مهمات و دمیج
        float ammoMultiplier = UpgradeValue(ammoUpgrade, 1f);
        damageMultiplier = UpgradeValue(damageUpgrade, 1f);

        // مهمات هر سلاح فعال = مهمات پایه × ضریب ارتقا
        for (int i = 0; i < DataManager.WeaponCount; i++)
        {
            if (weaponActive[i] && baseAmmo != null && i < baseAmmo.Length)
                startAmmo[i] = Mathf.RoundToInt(baseAmmo[i] * ammoMultiplier);
            else
                startAmmo[i] = 0;

            // مهمات باقی‌مانده در ابتدا برابر مهمات شروع است.
            remainingAmmo[i] = startAmmo[i];
        }

        // هشدار: اگر دمیج پایه‌ی یک سلاح فعال را فراموش کردی بنویسی
        for (int i = 0; i < DataManager.WeaponCount; i++)
        {
            if (weaponActive[i] && (baseDamage == null || i >= baseDamage.Length || baseDamage[i] <= 0f))
                Debug.LogWarning("RoundManager: دمیج پایه‌ی سلاح شماره‌ی " + i + " صفر است.");
        }

        // HP پایگاه از ارتقای سلامت
        baseHp = Mathf.Max(1, Mathf.RoundToInt(
            UpgradeValue(healthUpgrade, baseHpFallback)));
    }

    // انتخاب تصادفی سلاح‌ها
    // اول یکی از سه سلاح مستقل انتخاب می‌شود (همیشه)
    // بقیه‌ی جاها از سلاح‌های باقی‌مانده (شامل رهگیر) پر می‌شود، بدون تکرار
    // چون جای اول همیشه مستقل است، رهگیر هیچ‌وقت تنها نمی‌ماند
    private void PickWeapons(int count)
    {
        count = Mathf.Clamp(count, 1, DataManager.WeaponCount);

        for (int i = 0; i < weaponActive.Length; i++)
            weaponActive[i] = false;

        List<int> pool = new List<int>();
        for (int i = 0; i < DataManager.WeaponCount; i++)
            pool.Add(i);

        // سلاح اول: یکی از مستقل‌ها
        firstWeapon = IndependentWeapons[Random.Range(0, IndependentWeapons.Length)];
        weaponActive[firstWeapon] = true;
        pool.Remove(firstWeapon);

        // سلاح‌های بعدی: از باقی‌مانده‌ها
        for (int n = 1; n < count; n++)
        {
            int index = Random.Range(0, pool.Count);
            weaponActive[pool[index]] = true;
            pool.RemoveAt(index);
        }
    }

    // سلاح‌های انتخاب‌نشده را همراه با همه‌ی UI خودشان خاموش می‌کند
    // سلاح‌های انتخاب‌شده روشن می‌شوند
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

    // مقدار ارتقا در سطح فعلی بازیکن (اگر پروفایل خالی بود مقدار پشتیبان)
    private float UpgradeValue(UpgradeData upgrade, float fallback)
    {
        if (upgrade == null) return fallback;

        return upgrade.GetValue(DataManager.GetUpgradeLevel(upgrade.upgradeId));
    }

    // ------------------------------------------------------------
    // مقدارهایی که سلاح‌ها و پایگاه می‌خوانند
    // ------------------------------------------------------------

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

    // مهمات باقی‌مانده‌ی سلاح (۰ اتوکنون، ۱ هوی‌کنون، ۲ راکت لانچر، ۳ هومینگ میسل)
    public int GetRemainingAmmo(int weaponId)
    {
        if (weaponId < 0 || weaponId >= DataManager.WeaponCount) return 0;
        return remainingAmmo[weaponId];
    }

    // مجموع مهمات باقی‌مانده‌ی تمام سلاح‌های فعال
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

    // نسخه‌ی مخصوص نوع دکمه‌ی شلیک؛ ترتیب enum با شماره‌ی سلاح‌ها هماهنگ است.
    public bool TryConsumeAmmo(FireButtonType weaponType)
    {
        switch (weaponType)
        {
            case FireButtonType.AutoCannon: return TryConsumeAmmo(0);
            case FireButtonType.HeavyCannon: return TryConsumeAmmo(1);
            case FireButtonType.Rocket: return TryConsumeAmmo(2);
            case FireButtonType.HomingMissile: return TryConsumeAmmo(3);
            default: return false;
        }
    }

    // قبل از اجرای هر شلیک موفق صدا زده شود؛ اگر مهمات تمام شده باشد اجازه‌ی شلیک نمی‌دهد.
    public bool TryConsumeAmmo(int weaponId)
    {
        if (!IsWeaponActive(weaponId)) return false;
        if (remainingAmmo[weaponId] <= 0) return false;
        if (MissionManager.instance != null && MissionManager.instance.gameEnded) return false;
        if (Victory.instance == null || !Victory.instance.gameActive) return false;

        remainingAmmo[weaponId]--;

        // فقط وقتی مهمات همه‌ی سلاح‌های فعال تمام شد، احتمال باخت بررسی می‌شود.
        if (GetTotalRemainingAmmo() == 0 && ammoFailureCheckRoutine == null)
            ammoFailureCheckRoutine = StartCoroutine(CheckAmmoFailureAfterDelay());

        return true;
    }

    private IEnumerator CheckAmmoFailureAfterDelay()
    {
        // به آخرین گلوله/موشک فرصت می‌دهیم به هدف برسد.
        if (ammoFailureCheckDelay > 0f)
            yield return new WaitForSeconds(ammoFailureCheckDelay);

        ammoFailureCheckRoutine = null;
        CheckAmmoFailure();
    }

    // پس از برخورد گلوله هم صدا زده می‌شود تا نتیجه‌ی آخرین شلیک بررسی شود.
    public void CheckAmmoFailure()
    {
        if (roundEnded || GetTotalRemainingAmmo() > 0) return;
        if (MissionManager.instance == null) return;
        if (MissionManager.instance.gameEnded || MissionManager.instance.AllEnemys <= 0) return;
        if (Victory.instance == null || !Victory.instance.gameActive) return;

        MissionManager.instance.LoseBecauseNoAmmo();
    }

    // دمیج نهایی یک سلاح = دمیج پایه‌ی همان سلاح × ضریب ارتقا
    public float GetDamage(int weaponId)
    {
        if (weaponId < 0 || weaponId >= DataManager.WeaponCount) return 0f;
        if (baseDamage == null || weaponId >= baseDamage.Length) return 0f;

        return baseDamage[weaponId] * damageMultiplier;
    }

    // ضریب دمیج (اگر خودت خواستی دستی ضرب کنی)
    public float DamageMultiplier
    {
        get { return damageMultiplier; }
    }

    // HP شروع پایگاه
    public int BaseHp
    {
        get { return baseHp; }
    }

    // سلاحی که بازیکن باید با آن شروع کند (همیشه یکی از سلاح‌های مستقل است)
    // اسکریپت انتخاب سلاح، همین را در شروع دور انتخاب کند
    public int FirstActiveWeapon
    {
        get { return firstWeapon; }
    }

    // ------------------------------------------------------------
    // وسط دور
    // ------------------------------------------------------------

    // هر بار دشمنی نابود شد صدا بزن؛ سکه‌ی همان دشمن را بده
    // فقط در حافظه جمع می‌شود و ذخیره نمی‌شود (که بازی سنگین نشود)
    public void AddKill(int goldValue)
    {
        if (roundEnded) return;

        roundKills++;

        if (goldValue > 0)
            roundGold += goldValue;
    }

    // ------------------------------------------------------------
    // پایان دور
    // ------------------------------------------------------------

    // در برد یا باخت یک بار صدا بزن
    // برد: امتیاز و سکه‌ی تصادفی در بازه‌ی LevelData
    // باخت: فقط امتیاز کم می‌شود؛ سکه‌ی دشمن‌های زده‌شده می‌ماند
    public void EndRound(bool won)
    {
        if (roundEnded) return;
        roundEnded = true;

        if (levelData == null) return;

        int scoreChange;
        int winGold = 0;

        if (won)
        {
            scoreChange = levelData.winScore;
            winGold = levelData.winGold;

            DataManager.AddScore(scoreChange);
        }
        else
        {
            int loss = levelData.loseScore;

            // امتیاز زیر صفر نمی‌رود، پس تغییر واقعی را اندازه می‌گیریم
            int before = DataManager.Score;
            DataManager.RemoveScore(loss);
            scoreChange = DataManager.Score - before;
        }

        // ذخیره‌ی نتیجه برای صفحه‌ی نتیجه
        LastWon = won;
        LastScoreChange = scoreChange;
        LastGold = winGold + roundGold;
        LastKills = roundKills;

        CommitPending(winGold);
    }

    // سکه و کشته‌های جمع‌شده را یک‌جا ذخیره می‌کند
    private void CommitPending(int extraGold)
    {
        DataManager.AddGold(extraGold + roundGold);
        DataManager.AddKills(roundKills);

        roundGold = 0;
        roundKills = 0;
    }

    // وقتی بازیکن دکمه‌ی هوم را می‌زند یا بازی به پس‌زمینه می‌رود
    // سکه و کشته‌های جمع‌شده ذخیره می‌شوند که از دست نروند
    private void OnApplicationPause(bool paused)
    {
        if (paused && !roundEnded)
            CommitPending(0);
    }

    // عدد تصادفی بین کمترین و بیشترین (هر دو شامل)؛ اگر برعکس نوشته شده بود درستش می‌کند
    private int RandomBetween(int min, int max)
    {
        if (max < min)
        {
            int temp = min;
            min = max;
            max = temp;
        }

        return Random.Range(min, max + 1);
    }

    // ------------------------------------------------------------
    // جلوگیری از اشتباه در Inspector
    // ------------------------------------------------------------
    private void OnValidate()
    {
        if (baseAmmo == null || baseAmmo.Length != DataManager.WeaponCount)
            System.Array.Resize(ref baseAmmo, DataManager.WeaponCount);

        for (int i = 0; i < baseAmmo.Length; i++)
        {
            if (baseAmmo[i] < 0) baseAmmo[i] = 0;
        }

        if (baseDamage == null || baseDamage.Length != DataManager.WeaponCount)
            System.Array.Resize(ref baseDamage, DataManager.WeaponCount);

        for (int i = 0; i < baseDamage.Length; i++)
        {
            if (baseDamage[i] < 0f) baseDamage[i] = 0f;
        }

        if (baseHpFallback < 1) baseHpFallback = 1;

        if (weapons == null || weapons.Length != DataManager.WeaponCount)
            System.Array.Resize(ref weapons, DataManager.WeaponCount);

        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] == null) weapons[i] = new WeaponSlot();
        }
    }
}