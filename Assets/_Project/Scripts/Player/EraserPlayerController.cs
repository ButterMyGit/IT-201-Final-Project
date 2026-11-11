using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Feature 1 (Physics, core): grip-and-tip movement.
/// The eraser is a high-friction Rigidbody that is pushed above its center of mass, so hard
/// turns and hard brakes tip it. A gentle self-righting torque keeps it controllable.
/// WASD moves relative to the camera, Shift brakes (skids, costs Rubber).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class EraserPlayerController : MonoBehaviour
{
    [Header("Drive")]
    [SerializeField] private float moveSpeed = 10f;
    [Tooltip("How hard the eraser chases its target velocity (1/s).")]
    [SerializeField] private float velocityGain = 6f;
    [Tooltip("Maximum drive acceleration (units/s²). Sideways accelerations above ~8 tip the eraser; forward ones never do.")]
    [SerializeField] private float maxDriveAcceleration = 18f;
    [Tooltip("How far above the center of mass the push is applied (fraction of eraser height).")]
    [SerializeField] private float pushHeight = 0.5f;
    [Tooltip("Sideways acceleration cap when slow (below the tipping point).")]
    [SerializeField] private float lowSpeedSideAcceleration = 6f;
    [Tooltip("Sideways acceleration cap at full speed (above the tipping point: hard turns tip).")]
    [SerializeField] private float hardTurnSideAcceleration = 13f;
    [SerializeField] private float turnTorque = 45f;
    [SerializeField] private float turnDamping = 7f;

    [Header("Brake (Shift)")]
    [SerializeField] private float brakeDeceleration = 26f;
    [SerializeField] private float brakeRubberPerSecond = 2f;

    [Header("Tipping")]
    [Tooltip("Above this speed, hard turns and hard brakes start to tip the eraser.")]
    [SerializeField] private float tipSpeed = 6.5f;
    [Tooltip("Angle between travel and steering that counts as a hard turn.")]
    [SerializeField] private float hardTurnAngle = 75f;
    [SerializeField] private float turnTipTorque = 40f;
    [SerializeField] private float brakeTipTorque = 70f;

    [Header("Self-righting")]
    [Tooltip("Tilt (degrees) before the self-righting torque kicks in.")]
    [SerializeField] private float rightingTiltThreshold = 12f;
    [Tooltip("Only right itself when slower than this, so tumbles can play out.")]
    [SerializeField] private float rightingMaxSpeed = 5f;
    [SerializeField] private float rightingStrength = 14f;
    [SerializeField] private float rightingDamping = 3f;

    [Header("References")]
    [SerializeField] private Transform cameraTransform;

    private Rigidbody body;
    private BoxCollider box;
    private EraserRubber rubber;
    private TumbleDash dash;
    private Vector2 moveInput;
    private bool brakeHeld;
    private float groundedUntil;
    private Vector3 groundNormal = Vector3.up;

    /// <summary>Set by surfaces (graphite, glue, sandpaper): scales how hard the eraser can accelerate.</summary>
    public float GripMultiplier { get; set; } = 1f;
    /// <summary>Set by surfaces: scales top speed.</summary>
    public float SpeedMultiplier { get; set; } = 1f;
    /// <summary>Set by upgrades/shop.</summary>
    public float SpeedBonus { get; set; } = 1f;
    /// <summary>When true (dialogue, shop), movement input is ignored.</summary>
    public bool InputLocked { get; set; }

    public bool IsGrounded => Time.time < groundedUntil || ProbeGround();
    public bool IsBraking { get; private set; }
    public Vector3 GroundNormal => groundNormal;
    public float TiltAngle => Vector3.Angle(transform.up, Vector3.up);
    public Rigidbody Body => body;
    /// <summary>Largest tilt seen since the last reset (debug/tuning aid).</summary>
    public float MaxTilt { get; set; }
    public Vector2 MoveInput => moveInput;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        box = GetComponent<BoxCollider>();
        rubber = GetComponent<EraserRubber>();
        dash = GetComponent<TumbleDash>();
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.constraints = RigidbodyConstraints.None; // Week 2: free to tip.
        body.maxAngularVelocity = 20f;

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    private void Update()
    {
        moveInput = Vector2.zero;
        brakeHeld = false;
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || InputLocked)
        {
            return;
        }

        if (keyboard.wKey.isPressed) moveInput.y += 1f;
        if (keyboard.sKey.isPressed) moveInput.y -= 1f;
        if (keyboard.dKey.isPressed) moveInput.x += 1f;
        if (keyboard.aKey.isPressed) moveInput.x -= 1f;
        moveInput = Vector2.ClampMagnitude(moveInput, 1f);
        brakeHeld = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
    }

    private void FixedUpdate()
    {
        float height = box != null ? box.size.y * transform.lossyScale.y : 0.5f;
        Vector3 com = body.worldCenterOfMass;
        Vector3 velocity = body.linearVelocity;
        Vector3 horizontal = Vector3.ProjectOnPlane(velocity, Vector3.up);
        bool grounded = IsGrounded;
        bool upright = Vector3.Dot(transform.up, Vector3.up) > 0.5f;

        // --- Brake: strong slowdown applied low on the body, so hard brakes pitch the nose down.
        IsBraking = brakeHeld && grounded && horizontal.magnitude > 0.5f;
        if (IsBraking)
        {
            Vector3 brakeForce = -horizontal.normalized * Mathf.Min(brakeDeceleration, horizontal.magnitude / Time.fixedDeltaTime) * body.mass;
            body.AddForceAtPosition(brakeForce, com, ForceMode.Force);
            rubber?.Drain(brakeRubberPerSecond * Time.fixedDeltaTime, "brake");
        }

        // --- Drive: chase the camera-relative target velocity, pushing ABOVE the center of mass.
        Vector3 direction = GetCameraRelativeDirection(moveInput);
        bool dashing = dash != null && dash.IsDashing;
        if (grounded && upright && !IsBraking && !dashing && direction.sqrMagnitude > 0.0001f)
        {
            Vector3 target = direction * moveSpeed * SpeedMultiplier * SpeedBonus;
            Vector3 accel = (target - horizontal) * velocityGain;
            accel = Vector3.ProjectOnPlane(accel, groundNormal);
            accel = Vector3.ClampMagnitude(accel, maxDriveAcceleration * GripMultiplier);

            // Sideways (relative to the eraser's long axis) push is gentle at low speed and only
            // exceeds the ~8 units/s² tipping point in hard turns at speed.
            Vector3 side = transform.right;
            float lateral = Vector3.Dot(accel, side);
            float speed01 = Mathf.Clamp01(horizontal.magnitude / moveSpeed);
            float lateralCap = Mathf.Lerp(lowSpeedSideAcceleration, hardTurnSideAcceleration, speed01) * GripMultiplier;
            if (Mathf.Abs(lateral) > lateralCap)
            {
                accel -= side * (lateral - Mathf.Sign(lateral) * lateralCap);
            }

            Vector3 pushPoint = com + transform.up * (height * pushHeight);
            body.AddForceAtPosition(accel * body.mass, pushPoint, ForceMode.Force);

            // Yaw toward the direction of travel so the long side leads.
            Vector3 face = direction.sqrMagnitude > 0.01f ? direction : (horizontal.magnitude > 1f ? horizontal.normalized : Vector3.zero);
            if (face.sqrMagnitude > 0.01f)
            {
                Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
                float signedAngle = Vector3.SignedAngle(forward, face, Vector3.up) / 180f;
                float yawRate = Vector3.Dot(body.angularVelocity, Vector3.up);
                body.AddTorque(Vector3.up * (signedAngle * turnTorque - yawRate * turnDamping) * body.mass, ForceMode.Force);
            }
        }

        // --- Tipping: hard turns roll the eraser outward, hard brakes pitch its nose down.
        float speed = horizontal.magnitude;
        if (grounded && upright && !dashing && speed > tipSpeed)
        {
            float excess = (speed - tipSpeed) * body.mass;
            if (IsBraking)
            {
                Vector3 pitchAxis = Vector3.Cross(Vector3.up, horizontal.normalized);
                body.AddTorque(pitchAxis * brakeTipTorque * excess, ForceMode.Force);
            }
            else if (direction.sqrMagnitude > 0.01f && Vector3.Angle(horizontal, direction) > hardTurnAngle)
            {
                Vector3 inward = Vector3.ProjectOnPlane(direction, horizontal.normalized).normalized;
                Vector3 rollAxis = Vector3.Cross(Vector3.up, -inward);
                body.AddTorque(rollAxis * turnTipTorque * excess, ForceMode.Force);
            }
        }

        // --- Self-righting: gentle torque back to upright when tipped and moving slowly.
        float tilt = TiltAngle;
        MaxTilt = Mathf.Max(MaxTilt, tilt);
        if (tilt > rightingTiltThreshold && velocity.magnitude < rightingMaxSpeed && !dashing)
        {
            Vector3 axis = Vector3.Cross(transform.up, Vector3.up);
            if (axis.sqrMagnitude < 0.01f)
            {
                axis = transform.forward; // upside down: roll over the long axis
            }
            float strength = rightingStrength * Mathf.Clamp01(tilt / 90f + 0.3f);
            Vector3 damping = Vector3.ProjectOnPlane(body.angularVelocity, Vector3.up) * rightingDamping;
            body.AddTorque((axis.normalized * strength - damping) * body.mass, ForceMode.Force);
        }
    }

    private void OnCollisionStay(Collision collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector3 normal = collision.GetContact(i).normal;
            if (normal.y > 0.55f)
            {
                groundedUntil = Time.time + 0.12f;
                groundNormal = normal;
                return;
            }
        }
    }

    /// <summary>Spherecast down from the center of mass (works while the body sleeps).</summary>
    private bool ProbeGround()
    {
        if (body == null)
        {
            return false;
        }
        float halfHeight = (box != null ? box.size.y * transform.lossyScale.y : 0.5f) * 0.5f;
        int mask = ~(1 << gameObject.layer);
        if (Physics.SphereCast(body.worldCenterOfMass, 0.15f, Vector3.down, out RaycastHit hit, halfHeight + 0.2f, mask,
                QueryTriggerInteraction.Ignore) && hit.normal.y > 0.55f)
        {
            groundNormal = hit.normal;
            return true;
        }
        return false;
    }

    public Vector3 GetCameraRelativeDirection(Vector2 input)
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
        return Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);
    }
}
