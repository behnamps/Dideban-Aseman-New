using UnityEngine;

[CreateAssetMenu(
    fileName = "EnemyProfile",
    menuName = "Dideban/Enemy Profile",
    order = 10
)]
public class EnemyProfile : ScriptableObject
{
    [Header("مشخصات دشمن")]
    [Tooltip("نوعی که روی کامپوننت Enemy و EnemyWeaponType2 انتخاب شده است.")]
    public EnemyType type;

    [Tooltip("نام نمایشی اختیاری برای تشخیص راحت‌تر پروفایل در Project.")]
    public string displayName;

    [Header("مقادیر اصلی")]
    [Min(1f)]
    [Tooltip("حداکثر سلامتی دشمن.")]
    public float health = 100f;

    [Min(0f)]
    [Tooltip("مقدار آسیبی که دشمن وارد می‌کند.")]
    public float damage = 10f;

    [Min(0)]
    [Tooltip("مقدار طلایی که با نابودی دشمن دریافت می‌شود.")]
    public int goldReward = 10;

    [Header("تنظیمات سلاح دشمن")]
    [Min(0f)]
    [Tooltip("حداکثر فاصله‌ای که دشمن می‌تواند به بازیکن شلیک کند.")]
    public float range = 20f;

    [Min(0f)]
    [Tooltip("سرعت حرکت گلوله دشمن.")]
    public float bulletSpeed = 20f;

    [Min(0f)]
    [Tooltip("فاصله زمانی بین شلیک‌های دشمن.")]
    public float fireRate = 2f;

    private void OnValidate()
    {
        health = Mathf.Max(1f, health);
        damage = Mathf.Max(0f, damage);
        goldReward = Mathf.Max(0, goldReward);
        range = Mathf.Max(0f, range);
        bulletSpeed = Mathf.Max(0f, bulletSpeed);
        fireRate = Mathf.Max(0f, fireRate);
    }
}
