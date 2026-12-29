using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class WaveManager : MonoBehaviour
{
    public enum WaveDistribution
    {
        [InspectorName("Even - توزیع متعادل")]
        Even,
        [InspectorName("Front Loaded - فشار بیشتر در ابتدا")]
        FrontLoaded,
        [InspectorName("Back Loaded - فشار بیشتر در انتها")]
        BackLoaded,
        [InspectorName("Random - توزیع تصادفی")]
        Random
    }

    public enum WavePattern
    {
        Grouped,
        Mixed,
        Alternating,
        Burst,

        // فقط برای تبدیل تنظیمات ذخیره‌شده نسخه قبلی نگه داشته شده است.
        RandomOrder,

        ProgressiveAssault
    }

    [System.Serializable]
    private class EnemyRosterEntry
    {
        [Tooltip("Prefab باید در EnemyPM هم Pool داشته باشد.")]
        public GameObject prefab;

        [Min(1)]
        [Tooltip("حداقل تعداد این دشمن در کل مرحله؛ وقتی Max Count بیشتر از صفر باشد استفاده می‌شود.")]
        public int minCount = 2;

        [FormerlySerializedAs("totalCount")]
        [Min(0)]
        [Tooltip("حداکثر تعداد این دشمن در کل مرحله؛ صفر یعنی این دشمن در مرحله حضور ندارد. تعداد نهایی به‌صورت یکنواخت بین Min Count و Max Count انتخاب می‌شود.")]
        public int maxCount = 0;
    }

    private class EnemyGroup
    {
        public string enemyKey;
        public int count;

        // مقدار منفی یعنی استفاده از بازه معمول Spawn Delay.
        public float spawnInterval = -1f;
        public float delayAfterGroup;
    }

    private class Wave
    {
        public List<EnemyGroup> groups = new List<EnemyGroup>();
        public WavePattern pattern;
    }

    [Header("ترکیب دشمنان مرحله")]
    [SerializeField] private List<EnemyRosterEntry> enemyRoster = new List<EnemyRosterEntry>();

    // برای حفظ Prefabهای تنظیم‌شده در صحنه‌های نسخه قبلی.
    // OnValidate آن‌ها را به Enemy Roster جدید تبدیل می‌کند.
    [FormerlySerializedAs("allowedEnemyPrefabs")]
    [SerializeField, HideInInspector]
    private List<GameObject> legacyAllowedEnemyPrefabs = new List<GameObject>();

    [Header("تعداد موج‌ها")]
    [Min(1)] [SerializeField] private int minWaveCount = 2;
    [Min(1)] [SerializeField] private int maxWaveCount = 4;

    [Header("نحوه توزیع دشمنان بین موج‌ها")]
    [Tooltip("با ۸ دشمن و ۴ موج: Even = 2/2/2/2، Front Loaded = 3/2/2/1، Back Loaded = 1/2/2/3 و Random = توزیع نامتعادل تصادفی. برنامه نهایی هنگام فشردن دکمه شروع تولید می‌شود.")]
    [SerializeField] private WaveDistribution distributionMode = WaveDistribution.Even;

    [Header("الگوهای مجاز حمله")]
    [Tooltip("سیستم در هر موج یکی از الگوهای فعال و متناسب با دشمنان موجود را انتخاب می‌کند.")]
    [SerializeField] private List<WavePattern> enabledPatterns = new List<WavePattern>
    {
        WavePattern.Grouped,
        WavePattern.Mixed,
        WavePattern.Alternating,
        WavePattern.Burst,
        WavePattern.ProgressiveAssault
    };

    [Header("فاصله شروع موج‌ها")]
    [Min(0f)]
    [FormerlySerializedAs("firstWaveDelay")]
    [Tooltip("همین فاصله هم قبل از موج اول و هم پس از پایان هر موج و پاک‌سازی دشمنان، برای شروع موج بعدی استفاده می‌شود.")]
    [SerializeField] private float waveInterval = 2f;

    [Min(0f)] [SerializeField] private float minDelayBetweenSpawns = 0.4f;
    [Min(0f)] [SerializeField] private float maxDelayBetweenSpawns = 1f;

    [Header("تنظیمات گروه‌های حمله")]
    [Min(0f)]
    [Tooltip("فاصله ورود دشمنان داخل هر گروه Burst؛ مقدار کم باعث هجوم سریع‌تر می‌شود.")]
    [SerializeField] private float burstSpawnInterval = 0.08f;

    [Min(0f)] [SerializeField] private float minGroupPause = 1f;
    [Min(0f)] [SerializeField] private float maxGroupPause = 2f;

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
    private readonly Dictionary<string, int> enemyTotalsByKey = new Dictionary<string, int>();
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

    // ابتدا منتظر آماده‌شدن Pool می‌مانیم و بعد برنامه حمله را تولید می‌کنیم.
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

    // تعداد کل هر نوع دشمن از Enemy Roster خوانده می‌شود و بین موج‌ها تقسیم می‌شود.
    private bool GenerateWaves()
    {
        hasGeneratedWaves = false;
        validEnemyKeys.Clear();
        enemyTotalsByKey.Clear();
        generatedWaves.Clear();

        if (enemyRoster == null || enemyRoster.Count == 0)
        {
            Debug.LogError("WaveManager: فهرست Enemy Roster خالی است.", this);
            SetInfo("فهرست دشمنان تنظیم نشده است");
            return false;
        }

        foreach (EnemyRosterEntry entry in enemyRoster)
        {
            if (entry == null || entry.prefab == null || entry.maxCount <= 0)
                continue;

            if (!EnemyPM.instance.TryGetPoolKey(entry.prefab, out string key))
            {
                Debug.LogWarning("WaveManager: این Prefab در EnemyPM Pool ندارد: " + entry.prefab.name, this);
                continue;
            }

            if (!enemyTotalsByKey.ContainsKey(key))
            {
                enemyTotalsByKey.Add(key, 0);
                validEnemyKeys.Add(key);
            }

            // تعداد هر نوع دشمن به‌صورت یکنواخت از بازه Min Count تا Max Count انتخاب می‌شود.
            int effectiveMin = Mathf.Clamp(entry.minCount, 1, entry.maxCount);
            int selectedCount = Random.Range(effectiveMin, entry.maxCount + 1);

            // اگر یک Prefab دوبار در Roster ثبت شده باشد، انتخاب‌های تصادفی آن‌ها جمع می‌شوند.
            enemyTotalsByKey[key] += selectedCount;
        }

        totalEnemies = 0;
        foreach (KeyValuePair<string, int> item in enemyTotalsByKey)
            totalEnemies += item.Value;

        if (totalEnemies <= 0)
        {
            Debug.LogError("WaveManager: هیچ دشمن معتبری با تعداد بیشتر از صفر در Enemy Roster وجود ندارد.", this);
            SetInfo("تعداد دشمنان معتبر نیست");
            return false;
        }

        // تعداد موج هیچ‌وقت از تعداد کل دشمنان بیشتر نمی‌شود تا موج خالی نسازیم.
        int maxWaves = Mathf.Clamp(maxWaveCount, 1, totalEnemies);
        int minWaves = Mathf.Clamp(minWaveCount, 1, maxWaves);
        int waveCount = Random.Range(minWaves, maxWaves + 1);

        List<Dictionary<string, int>> waveAllocations = BuildWaveAllocations(waveCount);

        int allocatedTotal = 0;
        for (int i = 0; i < waveAllocations.Count; i++)
        {
            int waveEnemyCount = GetTotalCount(waveAllocations[i]);
            allocatedTotal += waveEnemyCount;

            Wave wave = GenerateWave(waveAllocations[i]);
            generatedWaves.Add(wave);
        }

        if (allocatedTotal != totalEnemies)
        {
            Debug.LogError("WaveManager: تعداد دشمنان تقسیم‌شده با Enemy Roster برابر نیست.", this);
            SetInfo("خطا در برنامه‌ریزی موج‌ها");
            generatedWaves.Clear();
            return false;
        }

        spawnedEnemies = 0;
        nextSpawnPointIndex = 0;
        lastSpawnPoint = null;
        lastPattern = null;

        MissionManager.instance.AllEnemys = totalEnemies;
        MissionManager.instance.SetEnemyUI(totalEnemies);
        hasGeneratedWaves = true;

        return true;
    }

    private List<Dictionary<string, int>> BuildWaveAllocations(int waveCount)
    {
        List<Dictionary<string, int>> allocations = new List<Dictionary<string, int>>();

        for (int i = 0; i < waveCount; i++)
            allocations.Add(new Dictionary<string, int>());

        foreach (KeyValuePair<string, int> enemy in enemyTotalsByKey)
        {
            int[] distributedCounts = DistributeEnemyCount(enemy.Value, waveCount);

            for (int waveIndex = 0; waveIndex < waveCount; waveIndex++)
            {
                if (distributedCounts[waveIndex] <= 0)
                    continue;

                allocations[waveIndex][enemy.Key] = distributedCounts[waveIndex];
            }
        }

        // حتی در حالت Random هم هیچ موجی بدون دشمن باقی نمی‌ماند.
        EnsureEveryWaveHasEnemies(allocations);

        return allocations;
    }

    private int[] DistributeEnemyCount(int count, int waveCount)
    {
        int[] result = new int[waveCount];

        if (count <= 0 || waveCount <= 0)
            return result;

        switch (distributionMode)
        {
            case WaveDistribution.Even:
                DistributeEvenly(count, result);
                break;

            case WaveDistribution.FrontLoaded:
                DistributeByWeight(count, result, true);
                break;

            case WaveDistribution.BackLoaded:
                DistributeByWeight(count, result, false);
                break;

            case WaveDistribution.Random:
                DistributeRandomly(count, result);
                break;
        }

        return result;
    }

    // تقسیم متعادل؛ اختلاف تعداد موج‌ها حداکثر یک دشمن خواهد بود.
    private void DistributeEvenly(int count, int[] result)
    {
        int baseCount = count / result.Length;
        int remainder = count % result.Length;

        for (int i = 0; i < result.Length; i++)
            result[i] = baseCount;

        List<int> waveOrder = new List<int>();
        for (int i = 0; i < result.Length; i++)
            waveOrder.Add(i);

        Shuffle(waveOrder);

        for (int i = 0; i < remainder; i++)
            result[waveOrder[i]]++;
    }

    // تخصیص وزن‌دار قطعی با روش Largest Remainder.
    // Front Loaded سهم بیشتری به موج‌های اول و Back Loaded به موج‌های آخر می‌دهد.
    private void DistributeByWeight(int count, int[] result, bool frontLoaded)
    {
        int waveCount = result.Length;
        int totalWeight = waveCount * (waveCount + 1) / 2;
        double[] fractionalParts = new double[waveCount];
        int allocated = 0;

        for (int i = 0; i < waveCount; i++)
        {
            int weight = frontLoaded ? waveCount - i : i + 1;
            double exactShare = (double)count * weight / totalWeight;
            int wholeShare = Mathf.FloorToInt((float)exactShare);

            result[i] = wholeShare;
            fractionalParts[i] = exactShare - wholeShare;
            allocated += wholeShare;
        }

        // باقیمانده‌ها بر اساس بزرگ‌ترین بخش اعشاری تخصیص داده می‌شوند.
        while (allocated < count)
        {
            int bestIndex = -1;
            double bestFraction = -1d;

            for (int i = 0; i < waveCount; i++)
            {
                bool betterFraction = fractionalParts[i] > bestFraction;
                bool sameFractionBetterTie =
                    System.Math.Abs(fractionalParts[i] - bestFraction) < 0.000001d &&
                    (bestIndex < 0 || (frontLoaded ? i < bestIndex : i > bestIndex));

                if (betterFraction || sameFractionBetterTie)
                {
                    bestFraction = fractionalParts[i];
                    bestIndex = i;
                }
            }

            if (bestIndex < 0)
                break;

            result[bestIndex]++;
            fractionalParts[bestIndex] = -1d;
            allocated++;
        }
    }

    // توزیع Random با سهم اولیه یک دشمن برای هر موج (در صورت امکان)،
    // سپس باقی دشمنان به شکل تصادفی پخش می‌شوند.
    private void DistributeRandomly(int count, int[] result)
    {
        int waveCount = result.Length;

        if (count < waveCount)
        {
            List<int> waveOrder = new List<int>();
            for (int i = 0; i < waveCount; i++)
                waveOrder.Add(i);

            Shuffle(waveOrder);

            for (int i = 0; i < count; i++)
                result[waveOrder[i]] = 1;

            return;
        }

        for (int i = 0; i < waveCount; i++)
            result[i] = 1;

        int remaining = count - waveCount;

        for (int i = 0; i < remaining; i++)
            result[Random.Range(0, waveCount)]++;

        // وقتی امکان توزیع نامتعادل وجود دارد، Random نباید اتفاقاً
        // دقیقاً همان خروجی Even را نمایش دهد.
        if (remaining > 0 && AreWaveCountsEqual(result))
        {
            List<int> donors = new List<int>();
            for (int i = 0; i < waveCount; i++)
            {
                if (result[i] > 1)
                    donors.Add(i);
            }

            if (donors.Count > 0 && waveCount > 1)
            {
                int donor = donors[Random.Range(0, donors.Count)];
                int receiver = Random.Range(0, waveCount - 1);

                if (receiver >= donor)
                    receiver++;

                result[donor]--;
                result[receiver]++;
            }
        }
    }

    private bool AreWaveCountsEqual(int[] counts)
    {
        if (counts == null || counts.Length < 2)
            return true;

        for (int i = 1; i < counts.Length; i++)
        {
            if (counts[i] != counts[0])
                return false;
        }

        return true;
    }

    private void EnsureEveryWaveHasEnemies(List<Dictionary<string, int>> allocations)
    {
        for (int emptyWave = 0; emptyWave < allocations.Count; emptyWave++)
        {
            if (GetTotalCount(allocations[emptyWave]) > 0)
                continue;

            int donorWave = -1;
            int donorCount = 1;

            for (int i = 0; i < allocations.Count; i++)
            {
                int count = GetTotalCount(allocations[i]);

                if (count > donorCount)
                {
                    donorCount = count;
                    donorWave = i;
                }
            }

            if (donorWave < 0)
                continue;

            List<string> donorKeys = new List<string>();

            foreach (KeyValuePair<string, int> item in allocations[donorWave])
            {
                if (item.Value > 0)
                    donorKeys.Add(item.Key);
            }

            if (donorKeys.Count == 0)
                continue;

            string selectedKey = donorKeys[Random.Range(0, donorKeys.Count)];
            allocations[donorWave][selectedKey]--;

            if (!allocations[emptyWave].ContainsKey(selectedKey))
                allocations[emptyWave][selectedKey] = 0;

            allocations[emptyWave][selectedKey]++;
        }
    }

    private int GetTotalCount(Dictionary<string, int> counts)
    {
        int total = 0;

        foreach (KeyValuePair<string, int> item in counts)
            total += item.Value;

        return total;
    }

    private Wave GenerateWave(Dictionary<string, int> enemyCounts)
    {
        Wave wave = new Wave();

        WavePattern pattern = ChoosePattern(enemyCounts);
        wave.pattern = pattern;
        lastPattern = pattern;

        switch (pattern)
        {
            case WavePattern.Grouped:
                BuildGroupedWave(wave, enemyCounts);
                break;

            case WavePattern.Mixed:
                BuildMixedWave(wave, enemyCounts);
                break;

            case WavePattern.Alternating:
                BuildAlternatingWave(wave, enemyCounts);
                break;

            case WavePattern.Burst:
                BuildBurstWave(wave, enemyCounts);
                break;

            case WavePattern.ProgressiveAssault:
                BuildProgressiveAssaultWave(wave, enemyCounts);
                break;

            // سازگاری با تنظیمات قدیمی؛ در نسخه جدید RandomOrder به Mixed تبدیل می‌شود.
            case WavePattern.RandomOrder:
            default:
                BuildMixedWave(wave, enemyCounts);
                break;
        }

        return wave;
    }

    // الگوهای نیازمند حداقل دو نوع دشمن یا دو دشمن را در صورت نبود شرایط حذف می‌کند.
    private WavePattern ChoosePattern(Dictionary<string, int> enemyCounts)
    {
        List<WavePattern> candidates = new List<WavePattern>();
        int totalCount = GetTotalCount(enemyCounts);
        int activeTypeCount = GetActiveKeys(enemyCounts).Count;

        if (enabledPatterns != null)
        {
            foreach (WavePattern pattern in enabledPatterns)
            {
                if (pattern == WavePattern.RandomOrder)
                    continue;

                bool needsTwoTypes = pattern == WavePattern.Mixed ||
                                     pattern == WavePattern.Alternating;

                bool needsMultipleEnemies = pattern == WavePattern.Burst ||
                                            pattern == WavePattern.ProgressiveAssault;

                if (needsTwoTypes && activeTypeCount < 2)
                    continue;

                if (needsMultipleEnemies && totalCount < 2)
                    continue;

                if (!candidates.Contains(pattern))
                    candidates.Add(pattern);
            }
        }

        if (candidates.Count == 0)
            return WavePattern.Grouped;

        // از تکرار الگوی موج قبلی تا جای ممکن جلوگیری می‌شود.
        if (candidates.Count > 1 && lastPattern.HasValue)
            candidates.Remove(lastPattern.Value);

        return candidates[Random.Range(0, candidates.Count)];
    }

    // Grouped: دشمنان هم‌نوع پشت سر هم و در دسته‌های جداگانه وارد می‌شوند.
    private void BuildGroupedWave(Wave wave, Dictionary<string, int> enemyCounts)
    {
        List<string> keys = GetActiveKeys(enemyCounts);
        Shuffle(keys);

        int totalRemaining = GetTotalCount(enemyCounts);

        for (int i = 0; i < keys.Count; i++)
        {
            string key = keys[i];
            int remainingOfType = enemyCounts[key];

            if (remainingOfType > 0)
            {
                totalRemaining -= remainingOfType;
                float pause = totalRemaining > 0 ? RandomGroupPause() : 0f;
                AddGroup(wave, key, remainingOfType, -1f, pause);
            }
        }
    }

    // Mixed: همه انواع دشمنان با ترتیب تصادفی و درهم‌آمیخته وارد می‌شوند.
    private void BuildMixedWave(Wave wave, Dictionary<string, int> enemyCounts)
    {
        Dictionary<string, int> remaining = new Dictionary<string, int>(enemyCounts);
        string previousKey = null;
        int totalRemaining = GetTotalCount(remaining);

        while (totalRemaining > 0)
        {
            List<string> choices = GetActiveKeys(remaining);

            if (choices.Count > 1 && !string.IsNullOrEmpty(previousKey))
                choices.Remove(previousKey);

            string key = choices[Random.Range(0, choices.Count)];

            AddGroup(wave, key, 1);
            remaining[key]--;
            totalRemaining--;
            previousKey = key;
        }
    }

    // Alternating: بین انواع دشمنان به شکل چرخشی جابه‌جا می‌شود.
    // در صورت وجود دو نوع دشمن، ورود آن‌ها یکی‌درمیان خواهد بود.
    private void BuildAlternatingWave(Wave wave, Dictionary<string, int> enemyCounts)
    {
        Dictionary<string, int> remaining = new Dictionary<string, int>(enemyCounts);
        List<string> keys = GetActiveKeys(remaining);
        Shuffle(keys);

        int totalRemaining = GetTotalCount(remaining);

        while (totalRemaining > 0)
        {
            for (int i = 0; i < keys.Count; i++)
            {
                string key = keys[i];

                if (remaining[key] <= 0)
                    continue;

                AddGroup(wave, key, 1);
                remaining[key]--;
                totalRemaining--;
            }
        }
    }

    // Burst: چند دشمن با فاصله بسیار کم وارد می‌شوند و سپس مکث ایجاد می‌شود.
    private void BuildBurstWave(Wave wave, Dictionary<string, int> enemyCounts)
    {
        Dictionary<string, int> remaining = new Dictionary<string, int>(enemyCounts);
        int totalRemaining = GetTotalCount(remaining);
        string previousKey = null;

        while (totalRemaining > 0)
        {
            List<string> choices = GetActiveKeys(remaining);

            if (choices.Count > 1 && !string.IsNullOrEmpty(previousKey))
                choices.Remove(previousKey);

            string key = choices[Random.Range(0, choices.Count)];
            int available = remaining[key];

            // اندازه هر Burst با توجه به تعداد باقی‌مانده همان دشمن انتخاب می‌شود؛ سقف مصنوعی ندارد.
            int groupCount = available > 1
                ? Random.Range(2, available + 1)
                : 1;
            remaining[key] -= groupCount;
            totalRemaining -= groupCount;

            float pause = totalRemaining > 0 ? RandomGroupPause() : 0f;

            AddGroup(wave, key, groupCount, burstSpawnInterval, pause);
            previousKey = key;
        }
    }

    // Progressive Assault: گروه‌ها به‌تدریج بزرگ‌تر و فاصله ورودشان کمتر می‌شود.
    private void BuildProgressiveAssaultWave(Wave wave, Dictionary<string, int> enemyCounts)
    {
        Dictionary<string, int> remaining = new Dictionary<string, int>(enemyCounts);
        int totalRemaining = GetTotalCount(remaining);
        int totalInWave = totalRemaining;
        int groupIndex = 0;

        while (totalRemaining > 0)
        {
            // گروه‌ها به‌تدریج بزرگ می‌شوند و به سقف ثابت محدود نیستند.
            int desiredGroupSize = groupIndex + 1;
            List<string> choices = GetKeysWithAtLeast(remaining, desiredGroupSize);

            if (choices.Count == 0)
                choices = GetActiveKeys(remaining);

            string key = choices[Random.Range(0, choices.Count)];
            int groupCount = Mathf.Min(remaining[key], desiredGroupSize);

            remaining[key] -= groupCount;
            totalRemaining -= groupCount;

            float progress = Mathf.Clamp01(
                1f - (float)totalRemaining / Mathf.Max(1, totalInWave)
            );

            float spawnInterval = Mathf.Lerp(
                maxDelayBetweenSpawns,
                minDelayBetweenSpawns,
                progress
            );

            float pause = totalRemaining > 0
                ? Mathf.Lerp(maxGroupPause, minGroupPause, progress)
                : 0f;

            AddGroup(wave, key, groupCount, spawnInterval, pause);
            groupIndex++;
        }
    }

    private void AddGroup(
        Wave wave,
        string key,
        int count,
        float spawnInterval = -1f,
        float delayAfterGroup = 0f)
    {
        if (count <= 0)
            return;

        EnemyGroup group = new EnemyGroup();
        group.enemyKey = key;
        group.count = count;
        group.spawnInterval = spawnInterval;
        group.delayAfterGroup = delayAfterGroup;
        wave.groups.Add(group);
    }

    private float RandomGroupPause()
    {
        return Random.Range(
            Mathf.Min(minGroupPause, maxGroupPause),
            Mathf.Max(minGroupPause, maxGroupPause)
        );
    }

    private List<string> GetActiveKeys(Dictionary<string, int> counts)
    {
        List<string> keys = new List<string>();

        foreach (KeyValuePair<string, int> item in counts)
        {
            if (item.Value > 0)
                keys.Add(item.Key);
        }

        return keys;
    }

    private List<string> GetKeysWithAtLeast(Dictionary<string, int> counts, int minCount)
    {
        List<string> keys = new List<string>();

        foreach (KeyValuePair<string, int> item in counts)
        {
            if (item.Value >= minCount)
                keys.Add(item.Key);
        }

        return keys;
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
        if (hasStarted)
            return;

        // از همان برنامه‌ای استفاده می‌کنیم که پیش از نمایش دکمه شروع
        // ساخته شده و تعداد آن در UI نمایش داده شده است؛ اینجا نباید دوباره تصادفی‌سازی شود.
        if (!hasGeneratedWaves || generatedWaves.Count == 0)
        {
            Debug.LogError("WaveManager: برنامه موج‌ها پیش از شروع آماده نیست.", this);
            SetInfo("برنامه موج‌ها آماده نیست");
            startButton.interactable = false;
            return;
        }

        LogGeneratedWavePlan(generatedWaves.Count);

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
        if (waveInterval > 0f)
            yield return new WaitForSeconds(waveInterval);

        if (MissionHasEnded())
            yield break;

        for (int w = 0; w < generatedWaves.Count; w++)
        {
            Wave wave = generatedWaves[w];
            bool hasSpawnedInWave = false;

            Debug.Log(
                "WaveManager: شروع موج " + (w + 1) +
                " از " + generatedWaves.Count +
                " | الگو: " + wave.pattern +
                " | دشمنان: " + GetWaveSpawnCount(wave),
                this
            );

            for (int g = 0; g < wave.groups.Count; g++)
            {
                EnemyGroup group = wave.groups[g];

                for (int n = 0; n < group.count; n++)
                {
                    if (MissionHasEnded())
                        yield break;

                    if (hasSpawnedInWave)
                    {
                        float spawnDelay = group.spawnInterval >= 0f
                            ? group.spawnInterval
                            : Random.Range(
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

            if (waveInterval > 0f)
                yield return new WaitForSeconds(waveInterval);

            if (MissionHasEnded())
                yield break;
        }
    }

    private void LogGeneratedWavePlan(int waveCount)
    {
        Debug.Log(
            "WaveManager: " + waveCount + " موج، " + totalEnemies +
            " دشمن | نحوه توزیع: " + distributionMode,
            this
        );

        for (int i = 0; i < generatedWaves.Count; i++)
        {
            Wave wave = generatedWaves[i];
            Dictionary<string, int> counts = new Dictionary<string, int>();

            foreach (EnemyGroup group in wave.groups)
            {
                if (!counts.ContainsKey(group.enemyKey))
                    counts[group.enemyKey] = 0;

                counts[group.enemyKey] += group.count;
            }

            string composition = "";
            foreach (KeyValuePair<string, int> item in counts)
            {
                if (composition.Length > 0)
                    composition += " | ";

                composition += item.Key + " x " + item.Value;
            }

            Debug.Log(
                "WaveManager: موج " + (i + 1) + "/" + waveCount +
                " | " + wave.pattern +
                " | " + GetWaveSpawnCount(wave) + " دشمن: " + composition,
                this
            );
        }
    }

    private int GetWaveSpawnCount(Wave wave)
    {
        int count = 0;

        foreach (EnemyGroup group in wave.groups)
            count += group.count;

        return count;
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
        // مهاجرت خودکار Prefabهای تنظیم‌شده در نسخه قبلی به Enemy Roster جدید.
        if ((enemyRoster == null || enemyRoster.Count == 0) &&
            legacyAllowedEnemyPrefabs != null &&
            legacyAllowedEnemyPrefabs.Count > 0)
        {
            enemyRoster = new List<EnemyRosterEntry>();

            foreach (GameObject prefab in legacyAllowedEnemyPrefabs)
            {
                if (prefab == null)
                    continue;

                enemyRoster.Add(new EnemyRosterEntry
                {
                    prefab = prefab,
                    maxCount = 0
                });
            }
        }

        minWaveCount = Mathf.Max(1, minWaveCount);
        maxWaveCount = Mathf.Max(minWaveCount, maxWaveCount);

        burstSpawnInterval = Mathf.Max(0f, burstSpawnInterval);

        minDelayBetweenSpawns = Mathf.Max(0f, minDelayBetweenSpawns);
        maxDelayBetweenSpawns = Mathf.Max(minDelayBetweenSpawns, maxDelayBetweenSpawns);

        minGroupPause = Mathf.Max(0f, minGroupPause);
        maxGroupPause = Mathf.Max(minGroupPause, maxGroupPause);
        waveInterval = Mathf.Max(0f, waveInterval);

        if (enemyRoster != null)
        {
            foreach (EnemyRosterEntry entry in enemyRoster)
            {
                if (entry != null)
                {
                    entry.maxCount = Mathf.Max(0, entry.maxCount);

                    // برای داده‌های قدیمی که هنوز Min Count ندارند، مقدار پیش‌فرض ۲ حفظ می‌شود.
                    if (entry.minCount < 1)
                        entry.minCount = 2;

                    // اگر حداقل از حداکثر بیشتر شود، حداقل با حداکثر برابر می‌شود.
                    // Max Count صفر یعنی دشمن غیرفعال است؛ در این حالت Min Count حفظ می‌شود.
                    if (entry.maxCount > 0)
                        entry.minCount = Mathf.Min(entry.minCount, entry.maxCount);
                }
            }
        }

        // الگوی RandomOrder در نسخه جدید با Mixed جایگزین شده است.
        // ProgressiveAssault نیز به فهرست الگوهای نسخه‌های قبلی اضافه می‌شود.
        if (enabledPatterns != null && enabledPatterns.Contains(WavePattern.RandomOrder))
        {
            enabledPatterns.RemoveAll(pattern => pattern == WavePattern.RandomOrder);

            if (!enabledPatterns.Contains(WavePattern.ProgressiveAssault))
                enabledPatterns.Add(WavePattern.ProgressiveAssault);
        }
    }
}
