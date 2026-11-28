using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyPM : MonoBehaviour
{
    public static EnemyPM instance;

    [System.Serializable]
    public class PoolItem
    {
        public string key;          // مثلا tank1
        public GameObject prefab;
        public int startCount = 10;
    }

    [SerializeField] private List<PoolItem> poolItems = new List<PoolItem>();

    [Tooltip("Objects created per frame during prewarm")]
    [SerializeField] private int createPerFrame = 3;

    private readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
    private readonly Dictionary<string, List<GameObject>> pools = new Dictionary<string, List<GameObject>>();

    // true یعنی ساخت اولیه تمام شده و می‌شود بازی را شروع کرد
    public bool IsReady { get; private set; }

    // کلید Pool مربوط به یک Prefab را پیدا می‌کند.
    public bool TryGetPoolKey(GameObject prefab, out string key)
    {
        key = null;

        if (prefab == null)
            return false;

        for (int i = 0; i < poolItems.Count; i++)
        {
            PoolItem item = poolItems[i];

            if (item.prefab == prefab &&
                !string.IsNullOrEmpty(item.key) &&
                pools.ContainsKey(item.key))
            {
                key = item.key;
                return true;
            }
        }

        return false;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogWarning("Duplicate EnemyPM found!", this);
            Destroy(gameObject);
            return;
        }

        instance = this;

        // اول دیکشنری‌ها برای همه‌ی ردیف‌ها پر می‌شوند تا Get همیشه کار کند
        foreach (PoolItem item in poolItems)
        {
            if (item.prefab == null || string.IsNullOrEmpty(item.key))
                continue;

            prefabs[item.key] = item.prefab;
            pools[item.key] = new List<GameObject>();
        }

        StartCoroutine(Prewarm());
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    // ساخت اولیه بین چند فریم پخش می‌شود تا لود صحنه قفل نکند
    private IEnumerator Prewarm()
    {
        int createdThisFrame = 0;

        foreach (PoolItem item in poolItems)
        {
            if (!pools.ContainsKey(item.key))
                continue;

            for (int n = 0; n < item.startCount; n++)
            {
                Create(item.key);
                createdThisFrame++;

                if (createdThisFrame >= createPerFrame)
                {
                    createdThisFrame = 0;
                    yield return null;
                }
            }
        }

        IsReady = true;
    }

    private GameObject Create(string key)
    {
        GameObject go = Instantiate(prefabs[key], transform);
        go.SetActive(false);
        pools[key].Add(go);
        return go;
    }

    public GameObject Get(string key, Vector3 position, Quaternion rotation)
    {
        if (!pools.TryGetValue(key, out List<GameObject> list))
        {
            Debug.LogWarning("Pool not found: " + key, this);
            return null;
        }

        GameObject go = null;

        for (int n = 0; n < list.Count; n++)
        {
            if (!list[n].activeSelf)
            {
                go = list[n];
                break;
            }
        }

        if (go == null)
            go = Create(key); // پول پر بود، یکی جدید بساز

        go.transform.SetPositionAndRotation(position, rotation);
        go.SetActive(true);
        return go;
    }
}