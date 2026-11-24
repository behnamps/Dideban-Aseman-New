using UnityEngine;
using UnityEngine.EventSystems;

public class FixedTouchField : MonoBehaviour, IPointerDownHandler, IPointerUpHandler{
    public static FixedTouchField Instance { get; private set; }

    [HideInInspector]
    public Vector2 TouchDist;

    [HideInInspector]
    public Vector2 PointerOld;

    private int PointerId;
    public bool Pressed;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("More than one FixedTouchField exists!");
            enabled = false;
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (!Pressed)
        {
            TouchDist = Vector2.zero;
            return;
        }

        // ورودی ماوس در کامپیوتر
        if (PointerId < 0)
        {
            Vector2 currentPosition = Input.mousePosition;

            TouchDist = currentPosition - PointerOld;
            PointerOld = currentPosition;

            return;
        }

        // پیدا کردن انگشت با شناسه‌ی واقعی آن
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);

            if (touch.fingerId == PointerId)
            {
                TouchDist = touch.position - PointerOld;
                PointerOld = touch.position;
                return;
            }
        }

        TouchDist = Vector2.zero;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (Pressed)
            return;

        Pressed = true;
        PointerId = eventData.pointerId;
        PointerOld = eventData.position;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != PointerId)
            return;

        Pressed = false;
        TouchDist = Vector2.zero;
    }
}