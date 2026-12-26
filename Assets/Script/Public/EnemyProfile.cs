using UnityEngine;

[CreateAssetMenu(
    fileName = "EnemyProfile",
    menuName = "Dideban/Enemy Profile",
    order = 10
)]
public class EnemyProfile : ScriptableObject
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
