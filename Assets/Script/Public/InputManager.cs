using UnityEngine;

public enum FireButtonType
{
    AutoCannon,
    HeavyCannon,
    Rocket,
    HomingMissile,
    Zoom
}

public class InputManager : MonoBehaviour
{
    #region Singleton

    public static InputManager instance;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogWarning("Duplicate InputManager found!", this);
            Destroy(this);
            return;
        }

        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    #endregion

    [Header("Movement")]
    public float inputVertical;
    public float inputHorizontal;

    [Header("Mouse")]
    public float inputMouseX;
    public float inputMouseY;

    [Header("Keys")]
    public bool key_Space;
    public bool key_U;
    public bool key_N;
    public bool key_P;
    public bool key_Esc;
    public bool key_M;

    [Header("Fire Buttons")]
    public FixedButton[] fireButtons;

    private void Update()
    {
        ReadMovementInput();
        ReadMouseInput();
        ReadKeyboardInput();
    }

    private void ReadMovementInput()
    {
        inputHorizontal = Input.GetAxis("Horizontal");
        inputVertical = Input.GetAxis("Vertical");
    }

    private void ReadMouseInput()
    {
        inputMouseX = Input.GetAxis("Mouse X");
        inputMouseY = Input.GetAxis("Mouse Y");
    }

    private void ReadKeyboardInput()
    {
        key_Space = Input.GetKey(KeyCode.Space);
        key_U = Input.GetKey(KeyCode.U);
        key_N = Input.GetKey(KeyCode.N);
        key_P = Input.GetKey(KeyCode.P);
        key_Esc = Input.GetKey(KeyCode.Escape);
        key_M = Input.GetKey(KeyCode.M);
    }

    public bool IsFireButtonPressed(FireButtonType type)
    {
        foreach (FixedButton button in fireButtons)
        {
            if (button == null)
                continue;

            if (button.buttonType == type &&
                button.isActiveShooting)
            {
                return true;
            }
        }

        return false;
    }
}