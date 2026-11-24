using UnityEngine;

public class PlayerLook : MonoBehaviour
{
    #region Input

    private const float legacyMouseScale = 0.1f;

    #endregion

    [Header("Look Settings")]
    // حساسیت نگاه (بعداً از SecurePrefs هم خوانده می‌شود)
    public float lookSensitivity = 5f;
    // هرچه بیشتر باشد حرکت دوربین نرم‌تر ولی کندتر می‌شود
    public float lookSmoothDamp = 0.1f;


    [Header("Rotation")]
    // زاویه‌ی هدف (چیزی که ماوس تعیین می‌کند)
    private float xRotation;
    private float yRotation;

    // زاویه‌ی فعلی (بعد از نرم‌شدن)، همین به transform اعمال می‌شود
    private float currentXRotation;
    private float currentYRotation;

    // سرعت‌های داخلی که SmoothDamp خودش نگه می‌دارد (دست نزن)
    private float xRotationV;
    private float yRotationV;

    [Space(10)]
    [Header("Up and Down")]
    // محدودیت نگاه به بالا و پایین
    public float minXRotation = -20f;
    public float maxXRotation = 30f;

    [Space(10)]
    [Header("Left and Right")]
    // محدودیت نگاه به بالا و پایین
    public float minYRotation = -90f;
    public float maxYRotation = 90f;

    // چرخش نهایی که هر فریم ساخته می‌شود
    private Quaternion newRotation;



    private void Start()
    {
        // خواندن حساسیت ذخیره‌شده؛ اگر نبود همان مقدار پیش‌فرض می‌ماند
        lookSensitivity = SecurePrefs.GetFloat(
            "GameSensitivity",
            lookSensitivity
        );

        // گرفتن زاویه‌ی شروع آبجکت تا دوربین اول بازی نپرد
        Vector3 startRotation = transform.localEulerAngles;

        xRotation = NormalizeAngle(startRotation.x);
        yRotation = NormalizeAngle(startRotation.y);

        // زاویه‌ی فعلی را برابر هدف می‌گذاریم تا در شروع نرم‌شدن اضافی نداشته باشیم
        currentXRotation = xRotation;
        currentYRotation = yRotation;
    }


    private void Update()
    {
        if (!Victory.instance.gameActive)
            return;

        Vector2 lookAxis = FixedTouchField.Instance != null ? FixedTouchField.Instance.TouchDist : Vector2.zero;

        // lookAmt.x = حرکت افقی ماوس ← چرخش چپ و راست
        yRotation += lookAxis.x * lookSensitivity * legacyMouseScale;

        // lookAmt.y = حرکت عمودی ماوس ← چرخش بالا و پایین
        // منفی است چون ماوس به بالا یعنی نگاه به بالا، و در یونیتی زاویه‌ی X منفی یعنی بالا
        xRotation -= lookAxis.y * lookSensitivity * legacyMouseScale;

        // محدود کردن نگاه به بالا و پایین
        xRotation = Mathf.Clamp(
            xRotation,
            minXRotation,
            maxXRotation
        );

        // محدود کردن نگاه به چپ و راست
        yRotation = Mathf.Clamp(
            yRotation,
            minYRotation,
            maxYRotation
        );

        // نرم کردن حرکت: زاویه‌ی فعلی آرام‌آرام به سمت زاویه‌ی هدف می‌رود
        currentXRotation = Mathf.SmoothDamp(currentXRotation, xRotation, ref xRotationV, lookSmoothDamp);
        currentYRotation = Mathf.SmoothDamp(currentYRotation, yRotation, ref yRotationV, lookSmoothDamp);

        // ساخت چرخش نهایی از دو زاویه (محور Z صفر است تا دوربین کج نشود)
        newRotation = Quaternion.Euler(currentXRotation, currentYRotation, 0f);

        // اعمال چرخش روی آبجکت
        transform.localRotation = newRotation;
    }


    // تبدیل زاویه از بازه‌ی 0 تا 360 به -180 تا 180
    // (چون Clamp روی عددهایی مثل 350 درجه درست کار نمی‌کند، ولی روی -10 کار می‌کند)
    private float NormalizeAngle(float angle)
    {
        if (angle > 180f)
            angle -= 360f;

        return angle;
    }
}