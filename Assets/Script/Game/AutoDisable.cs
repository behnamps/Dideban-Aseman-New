using UnityEngine;

public class AutoDisable : MonoBehaviour
{
    public float lifetime = 2f;

    private void OnEnable()
    {
        CancelInvoke();
        Invoke(nameof(Disable), lifetime);
    }

    private void Disable()
    {
        gameObject.SetActive(false);
    }
}