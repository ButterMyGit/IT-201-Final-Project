using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Third-person orbit camera. The mouse orbits around the target, the camera pulls in when
/// terrain is in the way, Esc frees the cursor and a click locks it again.
/// </summary>
public class ThirdPersonOrbitCamera : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("The object to orbit, usually the Player.")]
    [SerializeField] private Transform target;

    [Tooltip("Point on the target the camera looks at, in world units above its pivot.")]
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.2f, 0f);

    [Header("Orbit")]
    [SerializeField] private float distance = 8f;
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float minPitch = -20f;
    [SerializeField] private float maxPitch = 70f;
    [SerializeField] private bool invertY = false;

    [Header("Collision")]
    [Tooltip("Layers that push the camera in toward the target (set to Ground).")]
    [SerializeField] private LayerMask collisionMask;
    [SerializeField] private float collisionRadius = 0.3f;
    [SerializeField] private float minDistance = 1.5f;

    [Header("Smoothing")]
    [SerializeField] private float followSmoothTime = 0.05f;

    private float yaw;
    private float pitch = 20f;
    private Vector3 smoothedFocus;
    private Vector3 focusVelocity;

    public Transform Target
    {
        get => target;
        set => target = value;
    }

    private void Start()
    {
        Vector3 euler = transform.eulerAngles;
        yaw = euler.y;
        pitch = Mathf.Clamp(NormalizeAngle(euler.x), minPitch, maxPitch);
        if (target != null)
        {
            smoothedFocus = target.position + targetOffset;
        }
        LockCursor(true);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            LockCursor(false);
        }
        else if (mouse != null && Cursor.lockState != CursorLockMode.Locked &&
                 (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
        {
            LockCursor(true);
        }

        if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;
            yaw += delta.x;
            pitch += invertY ? delta.y : -delta.y;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        Vector3 focus = target.position + targetOffset;
        smoothedFocus = Vector3.SmoothDamp(smoothedFocus, focus, ref focusVelocity, followSmoothTime);

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 back = rotation * Vector3.back;

        float actualDistance = distance;
        if (Physics.SphereCast(smoothedFocus, collisionRadius, back, out RaycastHit hit, distance,
                collisionMask, QueryTriggerInteraction.Ignore))
        {
            actualDistance = Mathf.Max(minDistance, hit.distance);
        }

        transform.SetPositionAndRotation(smoothedFocus + back * actualDistance, rotation);
    }

    private static void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private static float NormalizeAngle(float angle)
    {
        angle %= 360f;
        return angle > 180f ? angle - 360f : angle;
    }
}
