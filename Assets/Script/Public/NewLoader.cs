using System.Collections.Generic;
using UnityEngine;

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

    [Header("Enemy Profiles")]
    public List<EnemyProfile> enemyLoader = new List<EnemyProfile>();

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
    }

    // پیدا کردن پروفایل دشمن بر اساس نوع آن
    public EnemyProfile GetData(EnemyType type)
    {
        for (int i = 0; i < enemyLoader.Count; i++)
        {
            if (enemyLoader[i] != null && enemyLoader[i].type == type)
                return enemyLoader[i];
        }

        Debug.LogWarning("No loader data found for enemy type: " + type);
        return null;
    }
}
