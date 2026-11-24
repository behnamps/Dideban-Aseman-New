using UnityEngine;

public class Intro : MonoBehaviour
{
    private void Awake()
    {
        // همیشه اجرای بازی از پنل صفر شروع شود
        SecurePrefs.SetInt("BackFromTheGame", 1);

        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 30;

        // رزولوشن رندر منو
        GraphicSettings.ApplyRenderResolution(1280);
    }
}