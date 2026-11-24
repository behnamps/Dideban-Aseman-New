using System.Collections;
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

    [System.Serializable]
    public class EnemyLoaderType
    {
        public string name;
        public EnemyType type;   // به جای string tag
        public float health;
        public float damage;
        public int gold_reward;
        public float Range;
        public float Bullet_Speed;
        public float Fire_Rate;
    }

    public List<EnemyLoaderType> enemyLoader = new List<EnemyLoaderType>();

    // پیدا کردن دیتا بر اساس اینام
    public EnemyLoaderType GetData(EnemyType type)
    {
        for (int i = 0; i < enemyLoader.Count; i++)
        {
            if (enemyLoader[i].type == type)
                return enemyLoader[i];
        }

        Debug.LogWarning("No loader data found for enemy type: " + type);
        return null;
    }
}