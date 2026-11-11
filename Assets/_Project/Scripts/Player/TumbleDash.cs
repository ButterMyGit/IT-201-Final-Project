using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Feature 2 (Physics, core): Tumble Dash. Space flips the eraser end over end with a burst of
/// torque and an impulse in the move direction. The ram damage of the dash comes from
/// <see cref="EraserCombat"/> (impact speed × mass), so faster tumbles hit harder.
/// </summary>
[RequireComponent(typeof(EraserPlayerController))]
public class TumbleDash : MonoBehaviour
{
    [SerializeField] private float dashSpeed = 15f;
    [SerializeField] private float upwardSpeed = 2.5f;
    [Tooltip("End-over-end spin added by the dash (rad/s).")]
    [SerializeField] private float flipSpin = 14f;
    [SerializeField] private float cooldown = 1.4f;
    [SerializeField] private float dashDuration = 0.9f;

    private EraserPlayerController controller;
    private Rigidbody body;
    private float readyAt;
    private float dashingUntil;

    public bool IsDashing => Time.time < dashingUntil;
    public float CooldownFraction => Mathf.Clamp01(1f - (readyAt - Time.time) / cooldown);
    /// <summary>Extra upward speed from the Bounce Hop upgrade.</summary>
    public float BounceHop { get; set; }
    public float CooldownMultiplier { get; set; } = 1f;

    private void Awake()
    {
        controller = GetComponent<EraserPlayerController>();
        body = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || controller.InputLocked || !keyboard.spaceKey.wasPressedThisFrame)
        {
            return;
        }
        TryDash();
    }

    public bool TryDash()
    {
        if (Time.time < readyAt || !controller.IsGrounded)
        {
            return false;
        }

        Vector3 direction = controller.GetCameraRelativeDirection(controller.MoveInput);
        if (direction.sqrMagnitude < 0.01f)
        {
            direction = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        }
        direction.Normalize();

        // Impulse forward (and a little up), then spin around the horizontal axis
        // perpendicular to travel so the eraser flips end over end.
        Vector3 velocity = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up);
        Vector3 boost = direction * Mathf.Max(0f, dashSpeed - Vector3.Dot(velocity, direction));
        body.AddForce(boost + Vector3.up * (upwardSpeed + BounceHop), ForceMode.VelocityChange);
        Vector3 flipAxis = Vector3.Cross(Vector3.up, direction).normalized;
        body.AddTorque(flipAxis * flipSpin, ForceMode.VelocityChange);

        readyAt = Time.time + cooldown * CooldownMultiplier;
        dashingUntil = Time.time + dashDuration;
        return true;
    }
}
