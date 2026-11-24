using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

public class GraphicSettings : MonoBehaviour
{
    public const string Key = "Graphic";
    public const string DefaultLevel = "Medium";

    private const float TargetDpi = 400f;

    private void Start()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;

        ApplyGraphic(GetSavedLevel());

//        Debug.Log(
//    $"Native: {Display.main.systemWidth}x{Display.main.systemHeight}\n" +
//    $"Rendering: {Display.main.renderingWidth}x{Display.main.renderingHeight}\n" +
//    $"DPI: {Screen.dpi}\n" +
//    $"Factor: {QualitySettings.resolutionScalingFixedDPIFactor}"
//);
    }

    public static string GetSavedLevel()
    {
        return PlayerPrefs.GetString(Key, DefaultLevel);
    }

    public static void ApplyGraphic(string level)
    {
        int targetResolution = 1280;

        PostProcessLayer.Antialiasing aa =
            PostProcessLayer.Antialiasing.FastApproximateAntialiasing;

        switch (level)
        {
            case "High":
                targetResolution = 1920;
                aa = PostProcessLayer.Antialiasing.SubpixelMorphologicalAntialiasing;
                break;

            case "Low":
                targetResolution = 1280;
                aa = PostProcessLayer.Antialiasing.None;
                break;

            default:
                targetResolution = 1280;
                aa = PostProcessLayer.Antialiasing.FastApproximateAntialiasing;
                break;
        }

        QualitySettings.antiAliasing = 0;

        ApplyRenderResolution(targetResolution);
        ApplyPostAA(aa);

        Debug.Log("Graphic Applied: " + level);
    }

    // تنظیم رزولوشن رندر با حفظ نسبت تصویر گوشی
    public static void ApplyRenderResolution(int targetLongSide)
    {
#if UNITY_ANDROID

        int width = Display.main.systemWidth;
        int height = Display.main.systemHeight;

        int maxSide = Mathf.Max(width, height);

        if (maxSide <= 0)
            return;

        float scale = Mathf.Min(1f, (float)targetLongSide / maxSide);

        float dpi = Screen.dpi;

        if (dpi <= 0)
            dpi = TargetDpi;

        float factor = scale * dpi / TargetDpi;

        QualitySettings.resolutionScalingFixedDPIFactor =
            Mathf.Clamp(factor, 0.1f, 3f);

        Debug.Log("Render Scale: " + factor);

#endif
    }

    private static void ApplyPostAA(PostProcessLayer.Antialiasing mode)
    {
        Camera cam = Camera.main;

        if (cam == null)
            return;

        PostProcessLayer layer = cam.GetComponent<PostProcessLayer>();

        if (layer != null)
            layer.antialiasingMode = mode;
    }
}