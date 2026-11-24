using UnityEngine;

// این فایل تنظیمات ریکویل یک سلاح رو نگه می‌داره
// از منوی Create > Sentry > Recoil Profile برای هر سلاح یکی بساز
[CreateAssetMenu(fileName = "RecoilProfile", menuName = "Sentry/Recoil Profile")]
public class RecoilProfile : ScriptableObject
{
    [Header("لگد دوربین (درجه)")]
    // چقدر دوربین به سمت بالا بره
    public float pitchKick = 1f;
    // حداکثر چرخش تصادفی چپ و راست
    public float yawKick = 0.3f;
    // حداکثر کج شدن تصادفی دوربین
    public float rollKick = 0.2f;

    [Header("حرکت و زوم")]
    // چقدر دوربین به عقب بره (متر)
    public float backKick = 0.02f;
    // چقدر FOV اضافه بشه (درجه)
    public float fovKick = 1f;

    [Header("لرزش")]
    // شدت لرزش اضافی بعد از هر شلیک (بین صفر و یک)
    public float shake = 0.05f;

    [Header("حس حرکت")]
    // سرعت رسیدن دوربین به حالت لگد (بیشتر = ضربه تیزتر)
    public float snappiness = 20f;
    // سرعت برگشتن دوربین به حالت اول (بیشتر = برگشت سریع‌تر)
    public float returnSpeed = 8f;
}