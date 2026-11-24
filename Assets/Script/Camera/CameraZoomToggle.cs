using UnityEngine;

public class CameraZoomToggle : MonoBehaviour
{
    [Header("FOV Settings")]
    [SerializeField] private float normalFOV = 60f;
    [SerializeField] private float zoomedFOV = 35f;
    [SerializeField] private float zoomSpeed = 120f;

    [Header("PC Testing")]
    [SerializeField] private bool enableMouseTesting = true;

    // دوربین واقعی بازی (اگر خالی بود، دوربین اصلی صحنه انتخاب می‌شود)
    [SerializeField] private Camera cam;

    // FOV هدفی که زوم می‌خواهد به آن برسد
    private float targetFOV;
    // FOV پایه که فقط زوم کنترلش می‌کند (بدون ریکویل)
    private float baseFOV;
    private bool isZoomed;

    public bool IsZoomed => isZoomed;

    private void Awake()
    {
        if (cam == null)
            cam = Camera.main;

        if (cam == null)
        {
            Debug.LogError("CameraZoomToggle: Camera not found!", this);
            enabled = false;
            return;
        }

        // شروع با FOV معمولی
        baseFOV = normalFOV;
        targetFOV = normalFOV;
        cam.fieldOfView = normalFOV;
    }

    private void Update()
    {
        if (cam == null) return;

        // تست زوم با کلیک راست ماوس در کامپیوتر
        if (enableMouseTesting && Input.GetMouseButtonDown(1))
            ToggleZoom();

        // حرکت نرم FOV پایه به سمت هدف (بدون ریکویل)
        baseFOV = Mathf.MoveTowards(
            baseFOV,
            targetFOV,
            zoomSpeed * Time.unscaledDeltaTime
        );

        // مقدار اضافه‌ی ریکویل را اگر سیستم وجود داشت می‌گیریم
        float recoilOffset = 0f;
        if (CameraRecoilSystem.Instance != null)
        {
            // وقتی زوم فعاله، لگد FOV هم متناسب با زوم کوچیک‌تر می‌شود
            // تا ضربه‌ها در حالت زوم زیادی شدید حس نشوند
            float zoomRatio = baseFOV / normalFOV;
            recoilOffset = CameraRecoilSystem.Instance.FovOffset * zoomRatio;
        }

        // FOV نهایی = FOV زوم + لگد ریکویل
        cam.fieldOfView = baseFOV + recoilOffset;
    }

    // این تابع را به OnClick دکمه متصل کن
    public void ToggleZoom()
    {
        SetZoom(!isZoomed);
    }

    public void SetZoom(bool zoom)
    {
        if (isZoomed == zoom) return;

        isZoomed = zoom;
        targetFOV = isZoomed ? zoomedFOV : normalFOV;

        // پخش صدای زوم
        if (DroneAudio.instance != null)
            DroneAudio.instance.Zoom();
    }

    private void OnDisable()
    {
        if (cam == null) return;

        // برگشت کامل به حالت اول وقتی اسکریپت غیرفعال می‌شود
        isZoomed = false;
        targetFOV = normalFOV;
        baseFOV = normalFOV;
        cam.fieldOfView = normalFOV;
    }
}