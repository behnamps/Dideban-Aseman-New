using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;

public class GraphicSettings : MonoBehaviour
{
    public const string Key = "Graphic";
    public const string DefaultLevel = "Medium";

    private const float HighRenderScale = 1.00f;
    private const float MediumRenderScale = 0.85f;
    private const float LowRenderScale = 0.70f;

    private void Start()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;

        ApplyGraphic(GetSavedLevel());
    }

    public static string GetSavedLevel()
    {
        return PlayerPrefs.GetString(Key, DefaultLevel);
    }

    public static void ApplyGraphic(string level)
    {
        float renderScale;
        PostProcessLayer.Antialiasing aa;

        switch (level)
        {
            case "High":
                renderScale = HighRenderScale;
                aa = PostProcessLayer.Antialiasing.SubpixelMorphologicalAntialiasing;
                break;

            case "Low":
                renderScale = LowRenderScale;
                aa = PostProcessLayer.Antialiasing.None;
                break;

            default:
                level = DefaultLevel;
                renderScale = MediumRenderScale;
                aa = PostProcessLayer.Antialiasing.FastApproximateAntialiasing;
                break;
        }

        QualitySettings.antiAliasing = 0;

        ApplyRenderScale(renderScale);
        ApplyPostAA(aa);

        Debug.Log("Graphic Applied: " + level);
    }

    private static void ApplyRenderScale(float scale)
    {
        Camera cam = Camera.main;

        bool supported = SystemInfo.supportsDynamicResolution;

#if UNITY_ANDROID
        supported = supported &&
                    SystemInfo.graphicsDeviceType == GraphicsDeviceType.Vulkan;
#endif

        if (cam == null)
        {
            ScalableBufferManager.ResizeBuffers(1f, 1f);
            Debug.LogWarning("Graphic Settings: Main Camera was not found. Render scale reset to 100%.");
            return;
        }

        cam.allowDynamicResolution = supported;

        if (!supported)
        {
            ScalableBufferManager.ResizeBuffers(1f, 1f);
            Debug.LogWarning(
                "Graphic Settings: Dynamic Resolution is not supported by the current device/API. " +
                "Rendering remains at native resolution."
            );
            return;
        }

        ScalableBufferManager.ResizeBuffers(scale, scale);

        Debug.Log(
            "Graphic Render Scale: " + scale +
            " | Graphics API: " + SystemInfo.graphicsDeviceType
        );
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