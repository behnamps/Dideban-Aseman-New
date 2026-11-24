using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class TapToStart : MonoBehaviour
{
    [SerializeField] private Text tapText;
    [SerializeField] private float blinkSpeed = 3f; // بیشتر = سریع‌تر
    [SerializeField] private Color textColor = Color.black;

    void Update()
    {
        // آلفا کامل بین 0 و 1 (در لحظه‌ی اوج دقیقاً 1 می‌شه)
        float alpha = Mathf.Clamp01(Mathf.PingPong(Time.time * blinkSpeed, 1f));

        Color c = textColor;
        c.a = alpha;
        tapText.color = c;

    }
}