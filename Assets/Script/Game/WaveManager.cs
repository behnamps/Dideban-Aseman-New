using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WaveManager : MonoBehaviour
{
    public enum WavePattern
    {
        Grouped,
        Mixed,
        Alternating,
        Burst,
        RandomOrder
    }

    private class EnemyGroup
    {
        public string enemyKey;
        public int count;
        public float delayAfterGroup;
    }

    private class Wave
    {
        public List<EnemyGroup> groups = new List<EnemyGroup>();
        public float delayAfterWave;
    }

    [Header("دشمن‌های مجاز این مرحله")]
    [Tooltip("Prefab دشمن‌هایی را که اجازه دارند در این مرحله ظاهر شوند، از Project به این لیست بکش.")]
    [SerializeField] private List<GameObject> allowedEnemyPrefabs = new List<GameObject>();

    [Header("تعداد موج‌ها (تنظیم جداگانه برای هر صحنه)")]
    [Min(1)] [SerializeField] private int minWaveCount = 3;
    [Min(1)] [SerializeField] private int maxWaveCount = 5;

    [Header("تعداد دشمن در هر موج")]
    [Min(1)] [SerializeField] private int minEnemiesPerWave = 2;
    [Min(1)] [SerializeField] private int maxEnemiesPerWave = 5;

    [Header("الگوهای مجاز موج")]
    [SerializeField] private List<WavePattern> enabledPatterns = new List<WavePattern>
    {
        WavePattern.Grouped,
        WavePattern.Mixed,
        WavePattern.Alternating,
        WavePattern.Burst,
        WavePattern.RandomOrder
    };

    [Header("زمان‌بندی اسپاون")]
    [Min(0f)] public float firstWaveDelay = 3f;
    [Min(0f)] [SerializeField] private float minDelayBetweenSpawns = 0.4f;
    [Min(0f)] [SerializeField] private float maxDelayBetweenSpawns = 1f;
    [Min(0f)] [SerializeField] private float minDelayAfterWave = 3f;
    [Min(0f)] [SerializeField] private float maxDelayAfterWave = 6f;
    [Min(0f)] [SerializeField] private float minBurstPause = 1f;
    [Min(0f)] [SerializeField] private float maxBurstPause = 2f;

    [Header("نقاط اسپاون")]
    public Transform[] spawnPoints;

    [Tooltip("اگر روشن باشد، موج بعدی بعد از نابودی همه دشمنان موج فعلی شروع می‌شود.")]
    public bool waitForWaveClear = true;

    [Header("پنل شروع بازی")]
    [SerializeField] private GameObject startPanel;
    [SerializeField] private Button startButton;
    [SerializeField] private TMP_Text infoText;

    private readonly List<Transform> validSpawnPoints = new List<Transform>();
    private readonly List<string> validEnemyKeys = new List<string>();
    private readonly List<Wave> generatedWaves = new List<Wave>();

    private int totalEnemies;
    private int spawnedEnemies;
    private int nextSpawnPointIndex;
    private Transform lastSpawnPoint;
    private bool hasStarted;
    private bool hasGeneratedWaves;
    private WavePattern? lastPattern;

    private void Start()
    {
        if (Victory.instance != null)
            Victory.instance.GameStatus(false);

        if (startPanel != null)
            startPanel.SetActive(true);

        if (startButton == null)
        {
            Debug.LogError("WaveManager: دکمه شروع در Inspector متصل نشده است.", this);
            SetInfo("دکمه شروع تنظیم نشده است");
            return;
        }

        startButton.interactable = false;
        startButton.gameObject.SetActive(false);
        startButton.onClick.RemoveListener(OnStartPressed);
        startButton.onClick.AddListener(OnStartPressed);

        CacheSpawnPoints();

        if (validSpawnPoints.Count == 0)
        {
            Debug.LogError("WaveManager: هیچ نقطه اسپاون معتبری تنظیم نشده است.", this);
            SetInfo("نقاط اسپاون تنظیم نشده‌اند");
            return;
        }

        if (MissionManager.instance == null)
        {
            Debug.LogError("WaveManager: مدیر مأموریت پیدا نشد.", this);
            SetInfo("مدیر مأموریت پیدا نشد");
            return;
        }

        StartCoroutine(WaitForPool());
    }

    // ابتدا منتظر آماده‌شدن Pool می‌مانیم و بعد موج‌ها را تولید می‌کنیم.
    private IEnumerator WaitForPool()
    {
        SetInfo("در حال آماده‌سازی دشمن‌ها...");

        while (EnemyPM.instance == null || !EnemyPM.instance.IsReady)
            yield return null;

        if (!GenerateWaves())
            yield break;

        yield return new WaitForSeconds(2f);

        SetInfo("آماده شروع");
        startButton.interactable = true;
        startButton.gameObject.SetActive(true);
    }

    // فقط کلیدهایی پذیرفته می‌شوند که در EnemyPM واقعاً Pool داشته باشند.
    private bool GenerateWaves()
    {
        validEnemyKeys.Clear();

        if (allowedEnemyPrefabs != null)
        {
            foreach (GameObject prefab in allowedEnemyPrefabs)
            {
                if (prefab == null)
                    continue;

                if (!EnemyPM.instance.TryGetPoolKey(prefab, out string key))
                {
                    Debug.LogWarning("WaveManager: این Prefab در EnemyPM Pool ندارد: " + prefab.name, this);
                    continue;
                }

                if (!validEnemyKeys.Contains(key))
                    validEnemyKeys.Add(key);
            }
        }

        if (validEnemyKeys.Count == 0)
        {
            Debug.LogError("WaveManager: هیچ Prefab معتبری در Allowed Enemy Prefabs انتخاب نشده است.", this);
            SetInfo("دشمن معتبری انتخاب نشده است");
            return false;
        }

        int minWaves = Mathf.Max(1, minWaveCount);
        int maxWaves = Mathf.Max(minWaves, maxWaveCount);
        int waveCount = Random.Range(minWaves, maxWaves + 1);

        generatedWaves.Clear();
        totalEnemies = 0;
        spawnedEnemies = 0;
        nextSpawnPointIndex = 0;
        lastSpawnPoint = null;
        lastPattern = null;

        for (int i = 0; i < waveCount; i++)
        {
            int minCount = Mathf.Max(1, minEnemiesPerWave);
            int maxCount = Mathf.Max(minCount, maxEnemiesPerWave);
            int enemyCount = Random.Range(minCount, maxCount + 1);

            generatedWaves.Add(GenerateWave(enemyCount));
            totalEnemies += enemyCount;
        }

        if (totalEnemies <= 0)
        {
            Debug.LogError("WaveManager: تعداد کل دشمنان صفر است.", this);
            SetInfo("تعداد دشمنان معتبر نیست");
            return false;
        }

        MissionManager.instance.AllEnemys = totalEnemies;
        MissionManager.instance.SetEnemyUI(totalEnemies);
        hasGeneratedWaves = true;

        Debug.Log("WaveManager: " + waveCount + " موج و " + totalEnemies + " دشمن برای این مرحله ساخته شد.", this);
        return true;
    }

    private Wave GenerateWave(int enemyCount)
    {
        Wave wave = new Wave();
        wave.delayAfterWave = Random.Range(
            Mathf.Min(minDelayAfterWave, maxDelayAfterWave),
            Mathf.Max(minDelayAfterWave, maxDelayAfterWave)
        );

        WavePattern pattern = ChoosePattern(enemyCount);
        lastPattern = pattern;

        switch (pattern)
        {
            case WavePattern.Grouped:
                BuildGroupedWave(wave, enemyCount);
                break;
            case WavePattern.Mixed:
                BuildMixedWave(wave, enemyCount);
                break;
            case WavePattern.Alternating:
                BuildAlternatingWave(wave, enemyCount);
                break;
            case WavePattern.Burst:
                BuildBurstWave(wave, enemyCount);
                break;
            default:
                BuildRandomWave(wave, enemyCount);
                break;
        }

        return wave;
    }

    // تا جای ممکن الگوی موج قبلی را دوباره انتخاب نمی‌کنیم.
    private WavePattern ChoosePattern(int enemyCount)
    {
        List<WavePattern> candidates = new List<WavePattern>();

        if (enabledPatterns != null)
        {
            foreach (WavePattern pattern in enabledPatterns)
            {
                bool needsTwoEnemies = pattern == WavePattern.Mixed ||
                                       pattern == WavePattern.Alternating;

                if (needsTwoEnemies && (validEnemyKeys.Count < 2 || enemyCount < 2))
                    continue;

                if (!candidates.Contains(pattern))
                    candidates.Add(pattern);
            }
        }

        if (candidates.Count == 0)
            return WavePattern.RandomOrder;

        if (candidates.Count > 1 && lastPattern.HasValue)
            candidates.Remove(lastPattern.Value);

        return candidates[Random.Range(0, candidates.Count)];
    }

    // گروهی: مثلاً چند تانک، سپس چند BMP.
    private void BuildGroupedWave(Wave wave, int enemyCount)
    {
        int maxGroups = Mathf.Min(3, Mathf.Min(enemyCount, validEnemyKeys.Count));
        int groupCount = maxGroups > 1 ? Random.Range(1, maxGroups + 1) : 1;

        List<string> keys = GetRandomUniqueKeys(groupCount);
        int remaining = enemyCount;

        for (int i = 0; i < groupCount; i++)
        {
            int groupsLeft = groupCount - i;
            int count = groupsLeft == 1
                ? remaining
                : Random.Range(1, remaining - groupsLeft + 2);

            AddGroup(wave, keys[i], count);
            remaining -= count;
        }
    }

    // ترکیبی: چند مدل انتخاب می‌شوند و ترتیب ورودشان مخلوط می‌شود.
    private void BuildMixedWave(Wave wave, int enemyCount)
    {
        int maxTypes = Mathf.Min(3, validEnemyKeys.Count);
        int typeCount = Random.Range(2, maxTypes + 1);
        List<string> selectedKeys = GetRandomUniqueKeys(typeCount);
        List<string> sequence = new List<string>();

        for (int i = 0; i < selectedKeys.Count; i++)
            sequence.Add(selectedKeys[i]);

        while (sequence.Count < enemyCount)
            sequence.Add(selectedKeys[Random.Range(0, selectedKeys.Count)]);

        Shuffle(sequence);

        for (int i = 0; i < sequence.Count; i++)
            AddGroup(wave, sequence[i], 1);
    }

    // متناوب: دو مدل به‌صورت یکی‌درمیان ظاهر می‌شوند.
    private void BuildAlternatingWave(Wave wave, int enemyCount)
    {
        string first = PickRandomKey();
        string second = PickRandomKey(first);

        for (int i = 0; i < enemyCount; i++)
            AddGroup(wave, i % 2 == 0 ? first : second, 1);
    }

    // هجوم گروهی: چند دشمن سریع می‌آیند و بعد مکث کوتاهی ایجاد می‌شود.
    private void BuildBurstWave(Wave wave, int enemyCount)
    {
        int remaining = enemyCount;
        string previousKey = null;

        while (remaining > 0)
        {
            int count = Mathf.Min(remaining, Random.Range(2, 4));
            string key = PickRandomKey(previousKey);
            float pause = remaining > count
                ? Random.Range(Mathf.Min(minBurstPause, maxBurstPause),
                               Mathf.Max(minBurstPause, maxBurstPause))
                : 0f;

            AddGroup(wave, key, count, pause);
            previousKey = key;
            remaining -= count;
        }
    }

    // تصادفی کامل: برای هر دشمن، مدل جداگانه انتخاب می‌شود.
    private void BuildRandomWave(Wave wave, int enemyCount)
    {
        for (int i = 0; i < enemyCount; i++)
            AddGroup(wave, PickRandomKey(), 1);
    }

    private void AddGroup(Wave wave, string key, int count, float delayAfterGroup = 0f)
    {
        EnemyGroup group = new EnemyGroup();
        group.enemyKey = key;
        group.count = count;
        group.delayAfterGroup = delayAfterGroup;
        wave.groups.Add(group);
    }

    private List<string> GetRandomUniqueKeys(int count)
    {
        List<string> pool = new List<string>(validEnemyKeys);
        Shuffle(pool);

        if (count < pool.Count)
            pool.RemoveRange(count, pool.Count - count);

        return pool;
    }

    private string PickRandomKey(string except = null)
    {
        if (validEnemyKeys.Count == 1)
            return validEnemyKeys[0];

        List<string> choices = new List<string>();

        foreach (string key in validEnemyKeys)
        {
            if (key != except)
                choices.Add(key);
        }

        if (choices.Count == 0)
            return validEnemyKeys[Random.Range(0, validEnemyKeys.Count)];

        return choices[Random.Range(0, choices.Count)];
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);
            T temp = list[i];
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }

    private void CacheSpawnPoints()
    {
        validSpawnPoints.Clear();

        if (spawnPoints == null)
            return;

        foreach (Transform point in spawnPoints)
        {
            if (point != null && !validSpawnPoints.Contains(point))
                validSpawnPoints.Add(point);
        }

        ShuffleSpawnPoints();
    }

    private void ShuffleSpawnPoints()
    {
        for (int i = validSpawnPoints.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);
            Transform temp = validSpawnPoints[i];
            validSpawnPoints[i] = validSpawnPoints[randomIndex];
            validSpawnPoints[randomIndex] = temp;
        }
    }

    private void OnStartPressed()
    {
        if (hasStarted || !hasGeneratedWaves)
            return;

        hasStarted = true;
        startButton.interactable = false;

        if (startPanel != null)
            startPanel.SetActive(false);

        if (Victory.instance != null)
            Victory.instance.GameStatus(true);

        if (DroneAudio.instance != null)
            DroneAudio.instance.MiniAlarm_1();

        StartCoroutine(RunWaves());
    }

    private IEnumerator RunWaves()
    {
        if (firstWaveDelay > 0f)
            yield return new WaitForSeconds(firstWaveDelay);

        if (MissionHasEnded())
            yield break;

        for (int w = 0; w < generatedWaves.Count; w++)
        {
            Wave wave = generatedWaves[w];
            bool hasSpawnedInWave = false;

            for (int g = 0; g < wave.groups.Count; g++)
            {
                EnemyGroup group = wave.groups[g];

                for (int n = 0; n < group.count; n++)
                {
                    if (MissionHasEnded())
                        yield break;

                    if (hasSpawnedInWave)
                    {
                        float spawnDelay = Random.Range(
                            Mathf.Min(minDelayBetweenSpawns, maxDelayBetweenSpawns),
                            Mathf.Max(minDelayBetweenSpawns, maxDelayBetweenSpawns)
                        );

                        if (spawnDelay > 0f)
                            yield return new WaitForSeconds(spawnDelay);
                    }

                    if (MissionHasEnded())
                        yield break;

                    if (SpawnEnemy(group.enemyKey))
                        hasSpawnedInWave = true;
                }

                if (MissionHasEnded())
                    yield break;

                if (group.delayAfterGroup > 0f)
                    yield return new WaitForSeconds(group.delayAfterGroup);
            }

            if (w == generatedWaves.Count - 1)
                break;

            if (waitForWaveClear)
            {
                while (AliveEnemies() > 0)
                {
                    if (MissionHasEnded())
                        yield break;

                    yield return null;
                }
            }

            if (wave.delayAfterWave > 0f)
                yield return new WaitForSeconds(wave.delayAfterWave);

            if (MissionHasEnded())
                yield break;
        }
    }

    private bool SpawnEnemy(string key)
    {
        if (validSpawnPoints.Count == 0 || EnemyPM.instance == null)
            return false;

        if (nextSpawnPointIndex >= validSpawnPoints.Count)
        {
            ShuffleSpawnPoints();
            nextSpawnPointIndex = 0;

            if (validSpawnPoints.Count > 1 && validSpawnPoints[0] == lastSpawnPoint)
            {
                int swapIndex = Random.Range(1, validSpawnPoints.Count);
                Transform temp = validSpawnPoints[0];
                validSpawnPoints[0] = validSpawnPoints[swapIndex];
                validSpawnPoints[swapIndex] = temp;
            }
        }

        Transform point = validSpawnPoints[nextSpawnPointIndex];
        nextSpawnPointIndex++;
        lastSpawnPoint = point;

        GameObject spawned = EnemyPM.instance.Get(key, point.position, point.rotation);

        if (spawned == null)
        {
            Debug.LogError("WaveManager: دشمن با کلید " + key + " ساخته نشد.", this);
            return false;
        }

        spawnedEnemies++;
        return true;
    }

    private int AliveEnemies()
    {
        if (MissionManager.instance == null)
            return 0;

        int notSpawnedYet = Mathf.Max(0, totalEnemies - spawnedEnemies);

        return Mathf.Max(
            0,
            MissionManager.instance.AllEnemys - notSpawnedYet
        );
    }

    private bool MissionHasEnded()
    {
        return MissionManager.instance == null || MissionManager.instance.gameEnded;
    }

    private void SetInfo(string message)
    {
        if (infoText != null)
            infoText.text = message;
    }

    private void OnValidate()
    {
        minWaveCount = Mathf.Max(1, minWaveCount);
        maxWaveCount = Mathf.Max(minWaveCount, maxWaveCount);

        minEnemiesPerWave = Mathf.Max(1, minEnemiesPerWave);
        maxEnemiesPerWave = Mathf.Max(minEnemiesPerWave, maxEnemiesPerWave);

        minDelayBetweenSpawns = Mathf.Max(0f, minDelayBetweenSpawns);
        maxDelayBetweenSpawns = Mathf.Max(minDelayBetweenSpawns, maxDelayBetweenSpawns);

        minDelayAfterWave = Mathf.Max(0f, minDelayAfterWave);
        maxDelayAfterWave = Mathf.Max(minDelayAfterWave, maxDelayAfterWave);

        minBurstPause = Mathf.Max(0f, minBurstPause);
        maxBurstPause = Mathf.Max(minBurstPause, maxBurstPause);
        firstWaveDelay = Mathf.Max(0f, firstWaveDelay);
    }
}
