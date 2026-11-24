using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class WaveManager : MonoBehaviour
{
    // مشخص می‌کند از یک نوع دشمن، چند عدد باید ساخته شود.
    [System.Serializable]
    public class EnemyGroup
    {
        // کلید دشمن در سیستم مدیریت پول دشمنان
        // این نام باید با کلید تعریف‌شده در EnemyPM یکسان باشد.
        public string enemyKey;

        // تعداد دشمنان این گروه در موج فعلی
        public int count;
    }

    // اطلاعات مربوط به یک موج از دشمنان
    [System.Serializable]
    public class Wave
    {
        // فهرست گروه‌های دشمن در این موج
        public List<EnemyGroup> groups = new List<EnemyGroup>();

        // مدت استراحت پس از پایان موج و قبل از شروع موج بعدی
        public float delayAfterWave = 5f;
    }

    [Header("تنظیمات موج‌ها")]

    public List<Wave> waves = new List<Wave>();     // فهرست تمام موج‌های مرحله

    public Transform[] spawnPoints;     // نقاطی که دشمنان می‌توانند در آن‌ها ظاهر شوند

    public float delayBetweenSpawns = 0.5f;     // فاصله زمانی بین ساخته‌شدن دشمنان

    public float firstWaveDelay = 3f;     // مدت انتظار قبل از شروع موج اول


    // اگر روشن باشد، موج بعدی پس از مرگ تمام دشمنان موج فعلی شروع می‌شود.
    // اگر خاموش باشد، موج بعدی پس از پایان زمان استراحت شروع خواهد شد.
    public bool waitForWaveClear = true;


    [Header("پنل شروع بازی")]

    [SerializeField] private GameObject startPanel;     // پنلی که پیش از شروع بازی نمایش داده می‌شود

    [SerializeField] private Button startButton;     // دکمه شروع بازی

    [SerializeField] private Text infoText;     // نوشته‌ای که وضعیت آماده‌بودن بازی را نمایش می‌دهد

    private int totalEnemies;     // تعداد کل دشمنان تمام موج‌ها

    private int spawnedEnemies;     // تعداد دشمنانی که تا این لحظه ساخته شده‌اند


    // جلوگیری از شروع چندباره موج‌ها با فشردن مکرر دکمه
    private bool hasStarted;

    // فهرست نقاط اسپاون معتبر
    private readonly List<Transform> validSpawnPoints = new List<Transform>();

    // شماره نقطه‌ای که نوبت استفاده از آن است
    private int nextSpawnPointIndex;

    // آخرین نقطه‌ای که برای اسپاون استفاده شده است
    private Transform lastSpawnPoint;


    private void Start()
    {
        //توقف شروع بازی
        Victory.instance.GameStatus(false);

        // نمایش پنل شروع بازی
        startPanel.SetActive(true);

        // تا آماده‌شدن سیستم دشمنان، دکمه شروع غیرفعال باشد
        startButton.interactable = false;
        startButton.gameObject.SetActive(false);

        // اجرای متد شروع بازی هنگام فشردن دکمه
        startButton.onClick.AddListener(OnStartPressed);


        // بررسی نقاط اسپاون و حذف نقاط خالی یا تکراری
        CacheSpawnPoints();

        // اگر نقطه اسپاون معتبری وجود نداشت، اجرای مرحله متوقف شود
        if (validSpawnPoints.Count == 0)
        {
            Debug.LogError(
                "هیچ نقطه اسپاون معتبری در WaveManager تنظیم نشده است."
            );

            infoText.text = "نقاط اسپاون تنظیم نشده‌اند";
            return;
        }


        // بررسی اینکه حداقل یک موج تعریف شده باشد
        if (waves == null || waves.Count == 0)
        {
            Debug.LogError("هیچ موجی در WaveManager تعریف نشده است.");

            infoText.text = "موجی تعریف نشده است";
            return;
        }


        // محاسبه تعداد کل دشمنان تمام موج‌ها
        foreach (Wave wave in waves)
        {
            // اگر اطلاعات موج معتبر نبود، از آن عبور کن
            if (wave == null || wave.groups == null)
                continue;

            foreach (EnemyGroup group in wave.groups)
            {
                // گروه نامعتبر یا گروه بدون دشمن را نادیده بگیر
                if (group == null || group.count <= 0 || string.IsNullOrWhiteSpace(group.enemyKey))
                {
                    continue;
                }

                // تعداد این گروه را به مجموع کل اضافه کن
                totalEnemies += group.count;
            }


        }


        // بررسی وجود مدیر مأموریت
        if (MissionManager.instance == null)
        {
            Debug.LogError("مدیر مأموریت پیدا نشد.");

            infoText.text = "مدیر مأموریت پیدا نشد";
            return;
        }

        // ثبت تعداد کل دشمنان در سیستم مأموریت
        // این عدد با مرگ دشمنان کاهش پیدا می‌کند.
        MissionManager.instance.AllEnemys = totalEnemies;
        MissionManager.instance.SetEnemyUI(totalEnemies);

        // منتظر آماده‌شدن سیستم پول دشمنان بمان
        StartCoroutine(WaitForPool());
    }


    // آماده‌سازی فهرست نقاط اسپاون
    private void CacheSpawnPoints()
    {
        // پاک‌کردن فهرست قبلی
        validSpawnPoints.Clear();

        // اگر آرایه نقاط اسپاون وجود ندارد، خارج شو
        if (spawnPoints == null)
            return;

        foreach (Transform point in spawnPoints)
        {
            // فقط نقاط معتبر را اضافه کن
            // از اضافه‌شدن یک نقطه تکراری جلوگیری می‌شود.
            if (point != null && !validSpawnPoints.Contains(point))
            {
                validSpawnPoints.Add(point);
            }
        }

        // ترتیب نقاط را به‌صورت تصادفی تغییر بده
        ShuffleSpawnPoints();
    }


    // مخلوط‌کردن ترتیب نقاط اسپاون
    private void ShuffleSpawnPoints()
    {
        // جابه‌جایی تصادفی عناصر فهرست
        for (int i = validSpawnPoints.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);

            Transform temp = validSpawnPoints[i];

            validSpawnPoints[i] = validSpawnPoints[randomIndex];

            validSpawnPoints[randomIndex] = temp;
        }
    }


    // منتظر بمان تا سیستم پول دشمنان آماده شود
    private IEnumerator WaitForPool()
    {
        infoText.text = ".... ¾±eo¶ ÁnHm¬nIM ÏIe nj";


        // تا زمانی که سیستم دشمنان آماده نشده، صبر کن
        while (EnemyPM.instance == null || !EnemyPM.instance.IsReady)
        {
            yield return null;
        }

        yield return new WaitForSeconds(2);

        // اکنون بازیکن می‌تواند بازی را شروع کند
        infoText.text = "kÃ¹¨ ¦Ã±¨ ÁpIM Ì»o{ ÁHoM";

        startButton.interactable = true;
        startButton.gameObject.SetActive(true);
    }


    // این متد هنگام فشردن دکمه شروع اجرا می‌شود
    private void OnStartPressed()
    {

        //فعال کردن بازی
        Victory.instance.GameStatus(true);

        DroneAudio.instance.MiniAlarm_1();

        // جلوگیری از شروع دوباره موج‌ها
        if (hasStarted)
            return;

        hasStarted = true;

        // جلوگیری از فشردن مجدد دکمه
        startButton.interactable = false;

        // بستن پنل شروع
        startPanel.SetActive(false);

        // آغاز اجرای موج‌های دشمنان
        StartCoroutine(RunWaves());
    }


    // مدیریت ترتیب اجرای تمام موج‌ها
    private IEnumerator RunWaves()
    {
        // قبل از موج اول کمی صبر کن
        if (firstWaveDelay > 0f)
        {
            yield return new WaitForSeconds(firstWaveDelay);
        }

        // ساختن زمان انتظار برای استفاده مجدد بین اسپاون‌ها
        WaitForSeconds spawnWait =
            new WaitForSeconds(Mathf.Max(0f, delayBetweenSpawns));


        // حرکت از موج اول تا آخرین موج
        for (int w = 0; w < waves.Count; w++)
        {
            Wave wave = waves[w];

            // مشخص می‌کند آیا در این موج دشمنی ساخته شده است
            bool hasSpawnedInWave = false;


            if (wave != null && wave.groups != null)
            {
                // بررسی گروه‌های دشمن در موج فعلی
                foreach (EnemyGroup group in wave.groups)
                {
                    // ردکردن گروه‌های نامعتبر
                    if (group == null ||
                        group.count <= 0 ||
                        string.IsNullOrWhiteSpace(group.enemyKey))
                    {
                        continue;
                    }

                    // ساخت دشمنان این گروه به تعداد مشخص‌شده
                    for (int n = 0; n < group.count; n++)
                    {
                        // بین دشمنان پشت‌سرهم فاصله ایجاد کن
                        if (hasSpawnedInWave &&
                            delayBetweenSpawns > 0f)
                        {
                            yield return spawnWait;
                        }

                        // ساخت دشمن از سیستم پول
                        SpawnEnemy(group.enemyKey);

                        hasSpawnedInWave = true;
                    }
                }
            }


            // پس از آخرین موج، دیگر موجی برای اجرا وجود ندارد
            // وضعیت پیروزی را MissionManager مدیریت می‌کند.
            if (w == waves.Count - 1)
                break;


            // اگر این گزینه روشن باشد، منتظر مرگ دشمنان بمان
            if (waitForWaveClear)
            {
                while (AliveEnemies() > 0)
                {
                    // بررسی مجدد در فریم بعدی
                    yield return null;
                }
            }


            // استراحت پس از موج فعلی و قبل از موج بعدی
            if (wave != null && wave.delayAfterWave > 0f)
            {
                yield return new WaitForSeconds(
                    wave.delayAfterWave
                );
            }
        }
    }


    // گرفتن دشمن از پول و قرار دادن آن در یکی از نقاط اسپاون
    private void SpawnEnemy(string key)
    {
        // اگر تمام نقاط فعلی استفاده شده‌اند،
        // ترتیب نقاط را دوباره به‌صورت تصادفی مخلوط کن.
        if (nextSpawnPointIndex >= validSpawnPoints.Count)
        {
            ShuffleSpawnPoints();

            // شروع مجدد از ابتدای فهرست
            nextSpawnPointIndex = 0;

            // تا حد امکان از تکرار فوری آخرین نقطه جلوگیری کن
            if (validSpawnPoints.Count > 1 &&
                validSpawnPoints[0] == lastSpawnPoint)
            {
                int swapIndex = Random.Range(
                    1,
                    validSpawnPoints.Count
                );

                Transform temp = validSpawnPoints[0];

                validSpawnPoints[0] = validSpawnPoints[swapIndex];

                validSpawnPoints[swapIndex] = temp;
            }
        }


        // انتخاب نقطه بعدی از فهرست
        Transform point = validSpawnPoints[nextSpawnPointIndex];

        // افزایش شماره برای استفاده از نقطه بعدی
        nextSpawnPointIndex++;

        // ذخیره آخرین نقطه استفاده‌شده
        lastSpawnPoint = point;


        // گرفتن دشمن از پول
        // آبجکت جدیدی در هر بار اسپاون ساخته نمی‌شود؛
        // سیستم EnemyPM دشمن را در صحنه فعال می‌کند.
        EnemyPM.instance.Get(
            key,
            point.position,
            point.rotation
        );

        // افزایش تعداد دشمنانی که ساخته شده‌اند
        spawnedEnemies++;
    }


    // محاسبه تعداد دشمنانی که اسپاون شده‌اند و هنوز زنده هستند
    private int AliveEnemies()
    {
        // اگر مدیر مأموریت موجود نباشد، تعداد زنده‌ها مشخص نیست
        if (MissionManager.instance == null)
            return 0;

        // تعداد دشمنانی که هنوز در موج‌های آینده ساخته نشده‌اند
        int notSpawnedYet = Mathf.Max(
            0,
            totalEnemies - spawnedEnemies
        );

        // تعداد کل باقی‌مانده را از تعداد دشمنان ساخته‌نشده جدا کن
        // نتیجه، تعداد دشمنان زنده‌ای است که تاکنون وارد مرحله شده‌اند.
        return Mathf.Max(
            0,
            MissionManager.instance.AllEnemys - notSpawnedYet
        );
    }
}