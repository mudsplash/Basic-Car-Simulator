using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private float sensitivity = 0.15f;
    [SerializeField] private InputActionReference lookAction;
    [SerializeField] private InputActionReference restartAction;

    [Header("Angle Limits")]
    [SerializeField] private float minPitch = -35f;
    [SerializeField] private float maxPitch = 45f;
    [SerializeField] private float maxYaw = 75f;

    private Vector2 lookInput;
    private float pitch;
    private float yaw;

    private void OnEnable()
    {
        lookAction.action.Enable();
        lookAction.action.performed += OnLook;
        lookAction.action.canceled += OnLook;
        restartAction.action.Enable();
        restartAction.action.performed += OnRestart;
    }

    private void OnDisable()
    {
        lookAction.action.performed -= OnLook;
        lookAction.action.canceled -= OnLook;
        restartAction.action.performed -= OnRestart;
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OnLook(InputAction.CallbackContext context)
    {
        lookInput = context.ReadValue<Vector2>();
    }
    private void OnRestart(InputAction.CallbackContext context)
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void LateUpdate()
    {
        if (lookInput == Vector2.zero) return;

        yaw += lookInput.x * sensitivity;
        // Subtracting because negative X rotation tilts the camera up in Unity
        pitch -= lookInput.y * sensitivity;

        yaw = Mathf.Clamp(yaw, -maxYaw, maxYaw);
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
    }
}