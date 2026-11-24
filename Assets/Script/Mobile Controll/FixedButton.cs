using UnityEngine;
using UnityEngine.EventSystems;

public class FixedButton : MonoBehaviour,
    IPointerUpHandler, IPointerDownHandler
{
    public FireButtonType buttonType;

    [HideInInspector]
    public bool isActiveShooting;

    public void OnPointerDown(PointerEventData eventData)
    {
        isActiveShooting = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isActiveShooting = false;
    }

    private void OnDisable()
    {
        isActiveShooting = false;
    }
}