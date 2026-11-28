using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Victory : MonoBehaviour
{
    public static Victory instance;

    [System.Serializable]
    public class RoundResultTextGroup
    {
        [Header("مقادیر نتیجه")]
        public TMP_Text killsText;
        public TMP_Text enemyGoldText;
        public TMP_Text stageGoldText;
        public TMP_Text totalGoldText;
        public TMP_Text scoreChangeText;
        public TMP_Text currentScoreText;

        public void Show(RoundManager round)
        {
            if (round == null) return;

            Set(killsText, round.LastKills.ToString());
            Set(enemyGoldText, FormatReward(round.LastEnemyGold));
            Set(stageGoldText, FormatReward(round.LastStageGold));
            Set(totalGoldText, FormatReward(round.LastGold));
            Set(scoreChangeText, FormatSigned(round.LastScoreChange));
            Set(currentScoreText, round.LastScoreAfter.ToString());
        }

        private static void Set(TMP_Text target, string value)
        {
            if (target != null)
                target.text = value;
        }

        private static string FormatReward(int value)
        {
            return value > 0 ? "+" + value : "0";
        }

        private static string FormatSigned(int value)
        {
            return value > 0 ? "+" + value : value.ToString();
        }
    }

    [Header("متن‌های پنل پیروزی")]
    public RoundResultTextGroup victoryResultTexts = new RoundResultTextGroup();

    [Header("متن‌های پنل شکست")]
    public RoundResultTextGroup loseResultTexts = new RoundResultTextGroup();

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogWarning("More than one Victory instance found!", this);
            return;
        }

        instance = this;
    }

    [Header("صدای پیروزی")]
    public AudioClip victoryClip;
    public AudioClip loseClip;
    public AudioSource audiosource;
    public bool gameActive = true;

    public void ShowRoundResult(bool won)
    {
        if (RoundManager.Instance == null)
            return;

        RoundResultTextGroup group = won ? victoryResultTexts : loseResultTexts;
        if (group != null)
            group.Show(RoundManager.Instance);
    }

    public void ShowVictory()
    {
        if (audiosource != null)
        {
            audiosource.loop = false;
            audiosource.Stop();

            if (victoryClip != null)
                audiosource.PlayOneShot(victoryClip);
        }

        gameActive = false;
    }

    public void PlayLoseMusic()
    {
        if (audiosource != null)
        {
            audiosource.loop = false;
            audiosource.Stop();

            if (loseClip != null)
                audiosource.PlayOneShot(loseClip);
        }
    }

    public void GameStatus(bool status)
    {
        gameActive = status;

        if (MissionManager.instance != null &&
            MissionManager.instance.controllFreack != null)
        {
            MissionManager.instance.controllFreack.SetActive(status);
        }
    }
}
