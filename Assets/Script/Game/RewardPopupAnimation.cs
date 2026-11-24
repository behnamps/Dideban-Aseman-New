using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class RewardPopupAnimation : MonoBehaviour
{
    [SerializeField] private float riseDistance = 70f;
    [SerializeField] private float duration = 0.8f;

    private RectTransform rect;
    private CanvasGroup canvasGroup;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
    }

    private void Start()
    {
        StartCoroutine(PlayAnimation());
    }

    private IEnumerator PlayAnimation()
    {
        Vector2 startPosition = rect.anchoredPosition;
        float elapsed = 0f;
        float animationDuration = Mathf.Max(0.01f, duration);

        while (elapsed < animationDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / animationDuration);

            // حرکت نرم به سمت بالا
            float smoothT = 1f - (1f - t) * (1f - t);

            rect.anchoredPosition =
                startPosition + Vector2.up * (riseDistance * smoothT);

            // محو شدن تدریجی
            canvasGroup.alpha = 1f - t;

            yield return null;
        }

        Destroy(gameObject);
    }
}