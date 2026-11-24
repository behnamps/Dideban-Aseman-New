using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

public class EnergySystem : MonoBehaviour
{
    #region Singleton

    public static EnergySystem instance;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
    }

    #endregion


    private const string ENERGY_KEY = "energy";
    private const string LAST_TIME_KEY = "lasttime";

    public int maxEnergy = 8;
    public int currentEnergy;
    public int chargePerMinute = 5;

    [Space(10)]
    public Text energyText;
    public bool energyChargeWorked;


    [Header("Message Panel")]
    public GameObject energyMasterPanel;
    public GameObject lowEnergy;
    public GameObject completeEnergy;
    public GameObject lowGold;


    private DateTime lastTime;
    private DateTime lastTimeOnePlus;


    private void Start()
    {
        LoadEnergy();
        SetTextEnergy(currentEnergy);

        CheckInStart();

        InvokeRepeating(nameof(CheckEnergy), 0f, 1f);
    }


    private void CheckEnergy()
    {
        if (currentEnergy >= maxEnergy)
            return;

        if (energyChargeWorked)
        {
            if (DateTime.Now >= lastTimeOnePlus)
            {
                AddEnergy(1);
                energyChargeWorked = false;
            }

            return;
        }

        energyChargeWorked = true;

        CalculateLastTime(chargePerMinute);
        LoadLastTime();
    }


    private void CalculateLastTime(int minutes)
    {
        DateTime now = DateTime.Now;

        lastTime = now;
        lastTimeOnePlus = now.AddMinutes(minutes);

        SecurePrefs.SetString(
            LAST_TIME_KEY,
            lastTime.ToString(CultureInfo.InvariantCulture)
        );

        SecurePrefs.Save();
    }


    private void LoadLastTime()
    {
        string savedTime = SecurePrefs.GetString(LAST_TIME_KEY, "");

        if (DateTime.TryParse(
            savedTime,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateTime savedDate))
        {
            lastTime = savedDate;
        }
        else
        {
            lastTime = DateTime.Now;
        }

        lastTimeOnePlus = lastTime.AddMinutes(chargePerMinute);
    }


    private void CheckInStart()
    {
        string savedTime = SecurePrefs.GetString(LAST_TIME_KEY, "");

        if (!DateTime.TryParse(
            savedTime,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out lastTime))
        {
            lastTime = DateTime.Now;
            return;
        }


        if (currentEnergy >= maxEnergy)
            return;


        DateTime now = DateTime.Now;

        while (currentEnergy < maxEnergy)
        {
            DateTime nextChargeTime =
                lastTime.AddMinutes(chargePerMinute);

            if (now < nextChargeTime)
            {
                lastTimeOnePlus = nextChargeTime;
                energyChargeWorked = true;
                break;
            }

            AddEnergy(1);

            lastTime = nextChargeTime;

            SecurePrefs.SetString(
                LAST_TIME_KEY,
                lastTime.ToString(CultureInfo.InvariantCulture)
            );

            SecurePrefs.Save();
        }
    }


    public void EnergyUse()
    {
        if (!TryUseEnergy())
        {
            ShowLowEnergy();
        }
    }


    public bool EnergyUseAndStartMission()
    {
        if (!TryUseEnergy())
        {
            ShowLowEnergy();
            return false;
        }

        return true;
    }


    private bool TryUseEnergy()
    {
        if (currentEnergy <= 0)
            return false;

        currentEnergy--;

        SetEnergy(currentEnergy);
        SetTextEnergy(currentEnergy);

        return true;
    }


    private void AddEnergy(int amount)
    {
        currentEnergy = Mathf.Min(
            currentEnergy + amount,
            maxEnergy
        );

        SetEnergy(currentEnergy);
        SetTextEnergy(currentEnergy);

        if (currentEnergy >= maxEnergy)
        {
            energyChargeWorked = false;
        }
    }


    public void AddEnergy_4(int paymentFee)
    {
        if (currentEnergy >= maxEnergy)
        {
            energyMasterPanel.SetActive(true);
            lowEnergy.SetActive(false);
            completeEnergy.SetActive(true);
            lowGold.SetActive(false);

            return;
        }


        if (!MenuGold.instance.SpendGold(paymentFee))
        {
            energyMasterPanel.SetActive(true);
            lowEnergy.SetActive(false);
            completeEnergy.SetActive(false);
            lowGold.SetActive(true);

            return;
        }


        AddEnergy(4);
    }


    private void ShowLowEnergy()
    {
        energyMasterPanel.SetActive(true);
        lowEnergy.SetActive(true);
        completeEnergy.SetActive(false);
        lowGold.SetActive(false);
    }


    public void SetEnergy(int value)
    {
        SecurePrefs.SetInt(ENERGY_KEY, value);
        SecurePrefs.Save();
    }


    public void LoadEnergy()
    {
        // اولین بار بازی را با انرژی کامل شروع می‌کنیم
        currentEnergy = SecurePrefs.GetInt(
            ENERGY_KEY,
            maxEnergy
        );
    }


    public void SetTextEnergy(int value)
    {
        if (energyText != null)
            energyText.text = value.ToString();
    }
}