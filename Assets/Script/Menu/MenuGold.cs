using UnityEngine;
using UnityEngine.UI;

public class MenuGold : MonoBehaviour
{
    public static MenuGold instance;

    private const string GOLD_KEY = "Gold";

    [SerializeField] private Text goldText;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
    }

    private void Start()
    {
        ShowGoldUI();
    }

    public void AddGold(int amount)
    {
        int currentGold = LoadGold();
        currentGold += amount;

        SaveGold(currentGold);
        SetUI(currentGold);
    }

    public bool SpendGold(int amount)
    {
        int currentGold = LoadGold();

        if (currentGold < amount)
            return false;

        currentGold -= amount;

        SaveGold(currentGold);
        SetUI(currentGold);

        return true;
    }

    private int LoadGold()
    {
        return SecurePrefs.GetInt(GOLD_KEY, 0);
    }

    private void SaveGold(int amount)
    {
        SecurePrefs.SetInt(GOLD_KEY, amount);
        SecurePrefs.Save();
    }

    private void ShowGoldUI()
    {
        SetUI(LoadGold());
    }

    private void SetUI(int value)
    {
        if (goldText != null)
            goldText.text = value.ToString();
    }
}