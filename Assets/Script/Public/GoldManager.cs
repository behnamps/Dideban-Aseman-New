using UnityEngine;
using UnityEngine.UI;

public class GoldManager : MonoBehaviour {

    #region Singlton Instance GoldManager
    public static GoldManager instance;

    private void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("More than one instance of Inventory found!");
            return;
        }
        instance = this;

    }

    #endregion

    int allMyGold;
    public int missionGoldRiward;
    public int totalEnemyReward;
    int total;


    Text myGold;

    public Text textVictoryEnemyReward;
    public Text textVictoryMissionReward;
    public Text textTotalReward;

    

	// Use this for initialization
	void Start () {
        myGold = GameObject.Find("Gold Text").GetComponent<Text>();
        //نمایش صفر سکه در ابتدای مرحله
        myGold.text = totalEnemyReward.ToString();
    }


    //جایزه دشمن و مقدار text 
    //آن بعد از نابودی هر دشمن بروز می شوند و در نهایت بعد از کلیک رویه کلید اتمام ماموریت تمامی حساب می شوند
  
    //نمایش جایزه دشمن
    public void SetReward(int newGold)
    {
        totalEnemyReward += newGold;
        myGold.text = totalEnemyReward.ToString();
        textVictoryEnemyReward.text = totalEnemyReward.ToString();
    }
    
    //نمایش جایزه مرحله
    public void SetMissionReward(int newGold)
    {
        missionGoldRiward = newGold;
        textVictoryMissionReward.text = missionGoldRiward.ToString();
    }

    //جمع کل جایزه و نمایش آن
    public void TotalReward()
    {
        total = missionGoldRiward + totalEnemyReward;
        textTotalReward.text = total.ToString();
    }

    //ذخیره جایزه کلی مرحله
    public void SetGold()
    {
        var loadGold = SecurePrefs.GetInt("gold");
        loadGold += total;
        SecurePrefs.SetInt("gold", loadGold);
    }


}
