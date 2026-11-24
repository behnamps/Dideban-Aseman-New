using System.Collections;
using UnityEngine;

public class PanelManager : MonoBehaviour
{
    [SerializeField] private float fadeDuration = 0.3f;
    [SerializeField] private CanvasGroup[] allPanels;   // اولین آیتم = پنل اصلی (اینترو)
    [SerializeField] private CanvasGroup[] sidePanels;  // پنل‌های ثابت: رایت پنل (طلا) و لفت پنل (تنظیمات و فروشگاه)

    private CanvasGroup currentPanel;
    private bool isSwitching = false;

    private void Start()
    {
        if (allPanels == null || allPanels.Length == 0)
        {
            Debug.LogWarning("PanelManager: لیست پنل‌ها خالیه.");
            return;
        }

        foreach (var p in allPanels)
        {
            if (p == null) continue;
            p.gameObject.SetActive(true);
            Hide(p);
        }

        // پنل‌های کناری همیشه فعال می‌مونن، فقط توی پنل اول مخفی‌ان
        foreach (var p in sidePanels)
        {
            if (p == null) continue;
            p.gameObject.SetActive(true);
            Hide(p);
        }

        currentPanel = allPanels[0];
        Show(currentPanel);
    }

    private void Show(CanvasGroup p)
    {
        p.alpha = 1f;
        p.interactable = true;
        p.blocksRaycasts = true;
    }

    private void Hide(CanvasGroup p)
    {
        p.alpha = 0f;
        p.interactable = false;
        p.blocksRaycasts = false;
    }

    // این تابع رو روی OnClick دکمه‌ها صدا بزن
    public void ShowPanel(CanvasGroup nextPanel)
    {
        if (isSwitching || nextPanel == currentPanel) return;
        StartCoroutine(CrossfadeRoutine(currentPanel, nextPanel));
    }

    private IEnumerator CrossfadeRoutine(CanvasGroup from, CanvasGroup to)
    {
        isSwitching = true;

        if (from != null)
        {
            from.interactable = false;
            from.blocksRaycasts = false;
        }
        to.interactable = false;
        to.blocksRaycasts = false;

        // اول پنل جدید بالا میاد، بعد پنل‌های کناری روش، تا همیشه دیده بشن
        to.transform.SetAsLastSibling();
        foreach (var p in sidePanels)
        {
            if (p != null) p.transform.SetAsLastSibling();
        }

        // پنل‌های کناری: توی همه‌ی پنل‌ها نمایش داده می‌شن به جز پنل اول
        bool showSidePanels = to != allPanels[0];
        float sideTarget = showSidePanels ? 1f : 0f;

        // آلفای شروع هر پنل کناری رو ذخیره می‌کنیم
        float[] sideStart = new float[sidePanels.Length];
        for (int i = 0; i < sidePanels.Length; i++)
        {
            sideStart[i] = sidePanels[i] != null ? sidePanels[i].alpha : 0f;
        }

        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / fadeDuration);

            if (from != null) from.alpha = 1f - k;
            to.alpha = k;

            for (int i = 0; i < sidePanels.Length; i++)
            {
                if (sidePanels[i] != null)
                    sidePanels[i].alpha = Mathf.Lerp(sideStart[i], sideTarget, k);
            }

            yield return null;
        }

        if (from != null) Hide(from);
        Show(to);

        foreach (var p in sidePanels)
        {
            if (p == null) continue;
            p.alpha = sideTarget;
            p.interactable = showSidePanels;
            p.blocksRaycasts = showSidePanels;
        }

        currentPanel = to;
        isSwitching = false;
    }
}