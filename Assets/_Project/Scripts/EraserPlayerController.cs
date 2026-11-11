using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Phase 0 third-person movement for the eraser.
/// WASD moves the eraser relative to the camera; the eraser turns to face where it is going.
/// Week 2 will remove the X/Z rotation freeze and push above the center of mass so hard turns tip it.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class EraserPlayerController : MonoBehaviour
{
    [Header("Movement")]
    [Tooltip("Top ground speed in units per second.")]
    [SerializeField] private float moveSpeed = 8f;

    [Tooltip("How quickly the eraser reaches top speed (units per second, per second).")]
    [SerializeField] private float acceleration = 40f;

    [Tooltip("How quickly the eraser slows down when no key is held.")]
    [SerializeField] private float deceleration = 30f;

    [Tooltip("Degrees per second the eraser turns to face its movement direction.")]
    [SerializeField] private float turnSpeed = 540f;

    [Header("References")]
    [Tooltip("Movement is relative to this transform. Defaults to the main camera.")]
    [SerializeField] private Transform cameraTransform;

    private Rigidbody body;
    private Vector2 moveInput;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.Continuous;
        // Phase 0: keep the eraser upright. Week 2 removes this freeze for grip-and-tip movement.
        body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    private void Update()
    {
        moveInput = Vector2.zero;
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.wKey.isPressed) moveInput.y += 1f;
        if (keyboard.sKey.isPressed) moveInput.y -= 1f;
        if (keyboard.dKey.isPressed) moveInput.x += 1f;
        if (keyboard.aKey.isPressed) moveInput.x -= 1f;
        moveInput = Vector2.ClampMagnitude(moveInput, 1f);
    }

    private void FixedUpdate()
    {
        Vector3 moveDirection = GetCameraRelativeDirection(moveInput);

        // Accelerate the horizontal velocity toward the target; leave vertical velocity to gravity.
        Vector3 velocity = body.linearVelocity;
        Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
        Vector3 target = moveDirection * moveSpeed;
        float rate = moveDirection.sqrMagnitude > 0.0001f ? acceleration : deceleration;
        horizontal = Vector3.MoveTowards(horizontal, target, rate * Time.fixedDeltaTime);
        body.linearVelocity = new Vector3(horizontal.x, velocity.y, horizontal.z);

        if (moveDirection.sqrMagnitude > 0.0001f)
        {
            Quaternion facing = Quaternion.LookRotation(moveDirection, Vector3.up);
            body.MoveRotation(Quaternion.RotateTowards(body.rotation, facing, turnSpeed * Time.fixedDeltaTime));
        }
    }

    private Vector3 GetCameraRelativeDirection(Vector2 input)
    {
        if (input.sqrMagnitude < 0.0001f)
        {
            return Vector3.zero;
        }

        Vector3 forward = Vector3.forward;
        Vector3 right = Vector3.right;
        if (cameraTransform != null)
        {
            forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
            right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
        }

        Vector3 direction = forward * input.y + right * input.x;
        return Vector3.ClampMagnitude(direction, 1f);
    }
}
