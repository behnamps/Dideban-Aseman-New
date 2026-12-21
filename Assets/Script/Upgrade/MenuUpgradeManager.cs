using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// مدیر ارتقاهای منو؛ مقادیر نهایی را محاسبه و مستقل از صحنه‌ی بازی در SecurePrefs ذخیره می‌کند.
[DefaultExecutionOrder(-1000)]
public class MenuUpgradeManager : MonoBehaviour
{
    // نام کلیدها در RoundManager نیز با همین الگو استفاده می‌شوند.
    private const string RoundAmmoKeyPrefix = "round_ammo_";
    private const string RoundDamageKeyPrefix = "round_damage_";
    private const string RoundBaseHpKey = "round_base_hp";

    public enum UpgradeType
    {
        Damage = DataManager.UpgradeWeapons,
        Ammo = DataManager.UpgradeAmmo,
        BaseHp = DataManager.UpgradeBase
    }

    [Serializable]
    private class UpgradeSettings
    {
        [Header("نمایش و قیمت")]
        public int maxLevel = 5;
        public int basePrice = 100;
        public float priceGrowth = 1.25f;

        [Header("مقدار ارتقا")]
        [Tooltip("برای دمیج و مهمات معمولاً 1 است؛ برای سلامت، HP پایه را وارد کن.")]
        public float baseValue = 1f;
        [Tooltip("مقداری که در هر سطح اضافه می‌شود.")]
        public float valuePerLevel = 0.1f;

        public bool IsMaxLevel(int level)
        {
            return level >= maxLevel;
        }

        public int GetPrice(int currentLevel)
        {
            currentLevel = Mathf.Max(0, currentLevel);

            double price = basePrice * Math.Pow(priceGrowth, currentLevel);

            if (price > 999999999d) return 999999999;
            if (price < 0d) return 0;

            return (int)Math.Round(price);
        }

        public float GetValue(int level)
        {
            level = Mathf.Clamp(level, 0, maxLevel);
            return Mathf.Max(0f, baseValue + valuePerLevel * level);
        }
    }

    [Serializable]
    private class UpgradeCard
    {
        public UpgradeType type;
        public Button button;
        public TMP_Text currentLevelText;
        public TMP_Text nextLevelText;
        public TMP_Text costText;
        public GameObject shopPanel;
    }

    private class ButtonBinding
    {
        public Button button;
        public UnityAction action;
    }

    [Header("تنظیمات ارتقای دمیج")]
    [SerializeField] private UpgradeSettings damageUpgrade = new UpgradeSettings
    {
        baseValue = 1f,
        valuePerLevel = 0.1f
    };

    [Header("تنظیمات ارتقای مهمات")]
    [SerializeField] private UpgradeSettings ammoUpgrade = new UpgradeSettings
    {
        baseValue = 1f,
        valuePerLevel = 0.1f
    };

    [Header("تنظیمات ارتقای سلامت پایگاه")]
    [SerializeField] private UpgradeSettings healthUpgrade = new UpgradeSettings
    {
        baseValue = 100f,
        valuePerLevel = 10f
    };

    [Header("مهمات پایه‌ی هر سلاح (قبل از ارتقا)")]
    [Tooltip("ترتیب ثابت: 0 اتوکنون، 1 هوی‌کنون، 2 راکت لانچر، 3 هومینگ میسل")]
    [SerializeField] private int[] baseAmmo = new int[DataManager.WeaponCount] { 200, 10, 5, 4 };

    [Header("دمیج پایه‌ی هر سلاح (قبل از ارتقا)")]
    [Tooltip("همان ترتیب مهمات: 0 اتوکنون، 1 هوی‌کنون، 2 راکت لانچر، 3 هومینگ میسل")]
    [SerializeField] private float[] baseDamage = new float[DataManager.WeaponCount];

    [Header("کارت‌های ارتقا")]
    [Tooltip("برای هر کارت، نوع ارتقا و Button و سه متن آن را متصل کن.")]
    [SerializeField] private UpgradeCard[] upgradeCards = new UpgradeCard[3];

    private readonly List<ButtonBinding> buttonBindings = new List<ButtonBinding>();

    // مقادیر نهایی پیش از خروج از منو ذخیره می‌شوند؛ صحنه‌ی بازی به این کامپوننت وابسته نیست.
    private void Awake()
    {
        BindButtons();
        SaveAllRoundSettings();
    }

    private void OnEnable()
    {
        DataManager.OnUpgradeChanged += OnUpgradeChanged;
    }

    private void OnDisable()
    {
        DataManager.OnUpgradeChanged -= OnUpgradeChanged;
    }

    private void Start()
    {
        RefreshAllCards();
    }

    private void OnDestroy()
    {
        UnbindButtons();
    }

    // ------------------------------------------------------------
    // مقادیر پایه‌ای که RoundManager می‌خواند
    // ------------------------------------------------------------

    public int GetBaseAmmo(int weaponId)
    {
        if (baseAmmo == null || weaponId < 0 || weaponId >= baseAmmo.Length)
            return 0;

        return Mathf.Max(0, baseAmmo[weaponId]);
    }

    public float GetBaseDamage(int weaponId)
    {
        if (baseDamage == null || weaponId < 0 || weaponId >= baseDamage.Length)
            return 0f;

        return Mathf.Max(0f, baseDamage[weaponId]);
    }

    public float DamageMultiplier
    {
        get
        {
            int level = DataManager.GetUpgradeLevel(DataManager.UpgradeWeapons);
            return damageUpgrade != null ? damageUpgrade.GetValue(level) : 1f;
        }
    }

    public float AmmoMultiplier
    {
        get
        {
            int level = DataManager.GetUpgradeLevel(DataManager.UpgradeAmmo);
            return ammoUpgrade != null ? ammoUpgrade.GetValue(level) : 1f;
        }
    }

    public int BaseHp
    {
        get
        {
            int level = DataManager.GetUpgradeLevel(DataManager.UpgradeBase);
            float value = healthUpgrade != null ? healthUpgrade.GetValue(level) : 100f;
            return Mathf.Max(1, Mathf.RoundToInt(value));
        }
    }


    // ------------------------------------------------------------
    // ذخیره‌ی مقادیر نهایی برای شروع مرحله
    // ------------------------------------------------------------

    private void SaveAllRoundSettings()
    {
        SaveDamageSettings();
        SaveAmmoSettings();
        SaveBaseHpSetting();
    }

    // ارتقای دمیج سراسری است؛ دمیج نهایی تمام سلاح‌ها ذخیره می‌شود.
    private void SaveDamageSettings()
    {
        float multiplier = DamageMultiplier;

        for (int i = 0; i < DataManager.WeaponCount; i++)
        {
            float finalDamage = GetBaseDamage(i) * multiplier;
            SecurePrefs.SetFloat(RoundDamageKeyPrefix + i, Mathf.Max(0f, finalDamage));
        }

        SecurePrefs.Save();
    }

    // ارتقای مهمات سراسری است؛ مهمات نهایی تمام سلاح‌ها ذخیره می‌شود.
    private void SaveAmmoSettings()
    {
        float multiplier = AmmoMultiplier;

        for (int i = 0; i < DataManager.WeaponCount; i++)
        {
            int finalAmmo = Mathf.Max(0, Mathf.RoundToInt(GetBaseAmmo(i) * multiplier));
            SecurePrefs.SetInt(RoundAmmoKeyPrefix + i, finalAmmo);
        }

        SecurePrefs.Save();
    }

    // ارتقای سلامت فقط روی HP پایه‌ی پایگاه اثر می‌گذارد.
    private void SaveBaseHpSetting()
    {
        SecurePrefs.SetInt(RoundBaseHpKey, BaseHp);
        SecurePrefs.Save();
    }

    // ------------------------------------------------------------
    // اتصال دکمه‌ها و خرید ارتقا
    // ------------------------------------------------------------

    private void BindButtons()
    {
        UnbindButtons();

        if (upgradeCards == null) return;

        for (int i = 0; i < upgradeCards.Length; i++)
        {
            UpgradeCard card = upgradeCards[i];
            if (card == null || card.button == null) continue;

            UpgradeType type = card.type;
            UnityAction action = () => BuyUpgrade(type);

            card.button.onClick.AddListener(action);
            buttonBindings.Add(new ButtonBinding
            {
                button = card.button,
                action = action
            });
        }
    }

    private void UnbindButtons()
    {
        for (int i = 0; i < buttonBindings.Count; i++)
        {
            ButtonBinding binding = buttonBindings[i];

            if (binding.button != null && binding.action != null)
                binding.button.onClick.RemoveListener(binding.action);
        }

        buttonBindings.Clear();
    }

    private void BuyUpgrade(UpgradeType type)
    {
        UpgradeSettings settings = GetSettings(type);
        if (settings == null) return;

        int upgradeId = (int)type;
        int level = DataManager.GetUpgradeLevel(upgradeId);

        if (settings.IsMaxLevel(level))
            return;

        int price = settings.GetPrice(level);

        if (price > 0 && !DataManager.TrySpendGold(price))
        {
            OpenShop(type);
            return;
        }

        // همان شناسه‌های قبلی استفاده می‌شوند؛ سطح‌های ذخیره‌شده‌ی بازیکن حفظ می‌شوند.
        DataManager.SetUpgradeLevel(upgradeId, level + 1);
    }

    private void OpenShop(UpgradeType type)
    {
        if (upgradeCards == null) return;

        for (int i = 0; i < upgradeCards.Length; i++)
        {
            UpgradeCard card = upgradeCards[i];

            if (card != null && card.type == type && card.shopPanel != null)
            {
                card.shopPanel.SetActive(true);
                return;
            }
        }
    }

    // ------------------------------------------------------------
    // به‌روزرسانی نوشته‌های کارت‌ها
    // ------------------------------------------------------------

    private void RefreshAllCards()
    {
        if (upgradeCards == null) return;

        for (int i = 0; i < upgradeCards.Length; i++)
            RefreshCard(upgradeCards[i]);
    }

    private void RefreshCard(UpgradeCard card)
    {
        if (card == null) return;

        UpgradeSettings settings = GetSettings(card.type);
        if (settings == null) return;

        int level = DataManager.GetUpgradeLevel((int)card.type);

        if (card.currentLevelText != null)
            card.currentLevelText.text = level.ToString();

        if (settings.IsMaxLevel(level))
        {
            if (card.nextLevelText != null) card.nextLevelText.text = "حداکثر";
            if (card.costText != null) card.costText.text = "-";
        }
        else
        {
            if (card.nextLevelText != null) card.nextLevelText.text = (level + 1).ToString();
            if (card.costText != null) card.costText.text = settings.GetPrice(level).ToString();
        }
    }

    private void OnUpgradeChanged(int upgradeId, int newLevel)
    {
        if (upgradeId < 0 || upgradeId >= DataManager.UpgradeCount)
            return;

        // فقط گروهی که ارتقایش تغییر کرده دوباره محاسبه و ذخیره می‌شود.
        switch (upgradeId)
        {
            case DataManager.UpgradeWeapons:
                SaveDamageSettings();
                break;
            case DataManager.UpgradeAmmo:
                SaveAmmoSettings();
                break;
            case DataManager.UpgradeBase:
                SaveBaseHpSetting();
                break;
        }

        RefreshAllCards();
    }

    private UpgradeSettings GetSettings(UpgradeType type)
    {
        switch (type)
        {
            case UpgradeType.Damage: return damageUpgrade;
            case UpgradeType.Ammo: return ammoUpgrade;
            case UpgradeType.BaseHp: return healthUpgrade;
            default: return null;
        }
    }

    // ------------------------------------------------------------
    // اعتبارسنجی مقادیر Inspector
    // ------------------------------------------------------------

    private void OnValidate()
    {
        ValidateSettings(damageUpgrade);
        ValidateSettings(ammoUpgrade);
        ValidateSettings(healthUpgrade);

        if (baseAmmo == null || baseAmmo.Length != DataManager.WeaponCount)
            Array.Resize(ref baseAmmo, DataManager.WeaponCount);

        if (baseDamage == null || baseDamage.Length != DataManager.WeaponCount)
            Array.Resize(ref baseDamage, DataManager.WeaponCount);

        for (int i = 0; i < baseAmmo.Length; i++)
            baseAmmo[i] = Mathf.Max(0, baseAmmo[i]);

        for (int i = 0; i < baseDamage.Length; i++)
            baseDamage[i] = Mathf.Max(0f, baseDamage[i]);

        if (upgradeCards == null || upgradeCards.Length != DataManager.UpgradeCount)
            Array.Resize(ref upgradeCards, DataManager.UpgradeCount);

        for (int i = 0; i < upgradeCards.Length; i++)
        {
            if (upgradeCards[i] == null)
                upgradeCards[i] = new UpgradeCard { type = (UpgradeType)i };
        }
    }

    private void ValidateSettings(UpgradeSettings settings)
    {
        if (settings == null) return;

        settings.maxLevel = Mathf.Max(1, settings.maxLevel);
        settings.basePrice = Mathf.Max(0, settings.basePrice);
        settings.priceGrowth = Mathf.Max(1f, settings.priceGrowth);
        settings.baseValue = Mathf.Max(0f, settings.baseValue);
        settings.valuePerLevel = Mathf.Max(0f, settings.valuePerLevel);
    }
}