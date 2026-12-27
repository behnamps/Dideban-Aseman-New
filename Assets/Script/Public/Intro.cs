using UnityEngine;
using UnityEngine.UI;


public class Intro : MonoBehaviour
{
    [Header("نمایش ورژن بازی")]
    [SerializeField] private Text versionText;

    private void Awake()
    {
        // نمایش خودکار ورژن تعریف‌شده در Player Settings
        if (versionText != null)
            versionText.text = Application.version;

        // همیشه اجرای بازی از پنل صفر شروع شود
        SecurePrefs.SetInt("BackFromTheGame", 1);

        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 30;

        // رزولوشن رندر منو
        GraphicSettings.ApplyRenderResolution(1280);
    }
}