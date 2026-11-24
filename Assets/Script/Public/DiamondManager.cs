using UnityEngine;
using UnityEngine.UI;

public class DiamondManager : MonoBehaviour {


    #region Singlton Instance DiamondManager
    public static DiamondManager instance;

    private void Awake()
    {
        if (instance != null)
        {
            return;
        }
        instance = this;

        LoadUIDiamond();
    }

    #endregion

    public int allMyDiamond;

    [Header("UI Section")]
    public Text myDiamond;

    public void SetUIDiamond(int newDiamond)
    {
        SecurePrefs.SetInt("diamond", newDiamond);
        myDiamond.text = newDiamond.ToString();
    }

    public void LoadUIDiamond()
    {
        allMyDiamond = SecurePrefs.GetInt("diamond");
        myDiamond.text = allMyDiamond.ToString();
    }

    public void PlusDiamond(int newMyDiamond)
    {
        var currentDiamond = SecurePrefs.GetInt("diamond");
        currentDiamond += newMyDiamond;
        SetUIDiamond(currentDiamond);
    }

    public void ReduceDiamond(int diamondValue)
    {
        var currentDiamond = SecurePrefs.GetInt("diamond");
        currentDiamond -= diamondValue;
        SetUIDiamond(currentDiamond);
    }
}
