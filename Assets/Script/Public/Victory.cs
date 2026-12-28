using TMPro;
using UnityEngine;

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
            // نمایش Score فعلاً در پنل‌های برد و باخت غیرفعال است؛
            // محاسبه و ذخیره‌ی امتیاز در DataManager بدون تغییر باقی می‌ماند.
            Hide(scoreChangeText);
            Hide(currentScoreText);
        }

        private static void Set(TMP_Text target, string value)
        {
            if (target != null)
                target.text = value;
        }

        private static void Hide(TMP_Text target)
        {
            if (target != null)
                target.gameObject.SetActive(false);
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

    [Header("صدای نتیجه")]
    public AudioClip victoryClip;
    public AudioClip loseClip;
    public AudioSource audiosource; // تنها AudioSource فعال برای پخش صدای نتیجه

    [Tooltip("تمام AudioSourceهای مربوط به صدای محیط، سلاح‌ها و بازی را اینجا قرار بده؛ AudioSource همین اسکریپت به‌طور خودکار مستثنا می‌شود.")]
    public AudioSource[] audioSourcesToStop;

    public bool gameActive = true;

    public void ShowRoundResult(bool won)
    {
        if (RoundManager.Instance == null)
            return;

        RoundResultTextGroup group = won ? victoryResultTexts : loseResultTexts;
        if (group != null)
            group.Show(RoundManager.Instance);
    }

    // هنگام برد یا باخت، صداهای دیگر متوقف و غیرفعال می‌شوند؛ صدای نتیجه فعال می‌ماند.
    public void PlayResultAudio(bool won)
    {
        gameActive = false;
        StopOtherAudioSources();
        DroneAudio.instance.DisableAllSounds();  // توقف تمام صدای درون به خاطر اینکه همشون رویه یه آبجکت هستند

        if (audiosource == null)
            return;

        audiosource.enabled = true;
        audiosource.mute = false;
        audiosource.loop = false;
        audiosource.Stop();

        AudioClip resultClip = won ? victoryClip : loseClip;
        if (resultClip != null)
            audiosource.PlayOneShot(resultClip);
    }

    private void StopOtherAudioSources()
    {
        if (audioSourcesToStop == null)
            return;

        for (int i = 0; i < audioSourcesToStop.Length; i++)
        {
            AudioSource source = audioSourcesToStop[i];

            if (source == null || source == audiosource)
                continue;

            source.Stop();
            source.enabled = false;
        }
    }

    // برای سازگاری با فراخوانی‌های قدیمی
    public void ShowVictory()
    {
        PlayResultAudio(true);
    }

    public void PlayLoseMusic()
    {
        PlayResultAudio(false);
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
