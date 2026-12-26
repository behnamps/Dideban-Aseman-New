using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public enum EnemyType
{
    Tank72_Green,
    Tank72_Desert,
    BMP_Green,
    BMP_Desert,
    Suicide_Car,
    Suicide_Jeep,
    Hamvi
}

public class NewLoader : MonoBehaviour
{
    public static NewLoader i { get; private set; }

    [Header("پروفایل‌های دشمن")]
    [SerializeField] private List<EnemyProfile> enemyProfiles = new List<EnemyProfile>();

    // برای حفظ اطلاعات صحنه‌های قدیمی نگه داشته شده است.
    // NewLoader هنگام اجرا، این داده‌ها را به پروفایل موقت تبدیل می‌کند.
    // با قرار دادن EnemyProfile در فهرست بالا، پروفایل جدید اولویت خواهد داشت.
    [System.Serializable]
    public class EnemyLoaderType
    {
        public string name;
        public EnemyType type;
        public float health;
        public float damage;
        public int gold_reward;
        public float Range;
        public float Bullet_Speed;
        public float Fire_Rate;
    }

    [FormerlySerializedAs("enemyLoader")]
    [SerializeField, HideInInspector]
    private List<EnemyLoaderType> legacyEnemyLoader = new List<EnemyLoaderType>();

    private readonly Dictionary<EnemyType, EnemyProfile> profileLookup =
        new Dictionary<EnemyType, EnemyProfile>();

    private readonly List<EnemyProfile> legacyRuntimeProfiles =
        new List<EnemyProfile>();

    private bool profilesBuilt;

    private void Awake()
    {
        if (i != null && i != this)
        {
            Debug.LogError(
                "More than one NewLoader instance exists in the scene!",
                this
            );

            Destroy(gameObject);
            return;
        }

        i = this;
        BuildProfileLookup();
    }

    private void OnDestroy()
    {
        if (i == this)
            i = null;

        for (int index = 0; index < legacyRuntimeProfiles.Count; index++)
        {
            EnemyProfile profile = legacyRuntimeProfiles[index];

            if (profile == null)
                continue;

            if (Application.isPlaying)
                Destroy(profile);
            else
                DestroyImmediate(profile);
        }

        legacyRuntimeProfiles.Clear();
    }

    // اطلاعات دشمن را بر اساس نوع آن از پروفایل ScriptableObject می‌گیرد.
    public EnemyProfile GetData(EnemyType type)
    {
        if (!profilesBuilt)
            BuildProfileLookup();

        if (profileLookup.TryGetValue(type, out EnemyProfile profile))
            return profile;

        Debug.LogWarning("No enemy profile found for type: " + type, this);
        return null;
    }

    private void BuildProfileLookup()
    {
        profileLookup.Clear();
        profilesBuilt = true;

        // ابتدا پروفایل‌های واقعی پروژه ثبت می‌شوند.
        if (enemyProfiles != null)
        {
            for (int index = 0; index < enemyProfiles.Count; index++)
            {
                EnemyProfile profile = enemyProfiles[index];

                if (profile == null)
                    continue;

                if (profileLookup.ContainsKey(profile.type))
                {
                    Debug.LogWarning(
                        "NewLoader: More than one profile is assigned for enemy type " +
                        profile.type + ". The first profile will be used.",
                        this
                    );
                    continue;
                }

                profileLookup.Add(profile.type, profile);
            }
        }

        // سازگاری با صحنه‌های قدیمی: داده‌های ذخیره‌شده قبلی حذف نمی‌شوند.
        // فقط برای نوع‌هایی استفاده می‌شوند که هنوز پروفایل جدیدی ندارند.
        if (legacyEnemyLoader == null)
            return;

        for (int index = 0; index < legacyEnemyLoader.Count; index++)
        {
            EnemyLoaderType oldData = legacyEnemyLoader[index];

            if (oldData == null || profileLookup.ContainsKey(oldData.type))
                continue;

            EnemyProfile runtimeProfile = ScriptableObject.CreateInstance<EnemyProfile>();
            runtimeProfile.hideFlags = HideFlags.DontSave;
            runtimeProfile.type = oldData.type;
            runtimeProfile.displayName = oldData.name;
            runtimeProfile.health = oldData.health;
            runtimeProfile.damage = oldData.damage;
            runtimeProfile.goldReward = oldData.gold_reward;
            runtimeProfile.range = oldData.Range;
            runtimeProfile.bulletSpeed = oldData.Bullet_Speed;
            runtimeProfile.fireRate = oldData.Fire_Rate;

            legacyRuntimeProfiles.Add(runtimeProfile);
            profileLookup.Add(runtimeProfile.type, runtimeProfile);
        }
    }
}
