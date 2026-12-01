using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Feature 11 (Economy, core): Shavings, and Grinder the pocket sharpener.
/// Grinder follows the eraser (SmoothDamp), auto-latches onto nearby pencils and snapped halves,
/// and launches at the pencil under the crosshair with Q (costs charge). While latched it holds
/// the pencil still and grinds its length into Shavings. It also pries out impaled Stabbers.
/// Erasing scribbles charges it (Feature 12).
/// </summary>
public class GrinderPet : MonoBehaviour
{
    private enum State
    {
        Follow,
        Flying,
        Grinding,
        Returning,
    }

    public static GrinderPet Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    [SerializeField] private Transform model;
    [SerializeField] private Vector3 followOffset = new Vector3(1.4f, 1.6f, -1.2f);
    [SerializeField] private float followSmoothTime = 0.25f;
    [SerializeField] private float flySpeed = 28f;

    [Header("Grinding")]
    [SerializeField] private float grindRate = 18f;
    [SerializeField] private float shavingsPerLength = 0.5f;
    [SerializeField] private float grindSeconds = 3f;
    [Tooltip("Auto-latches grind for less time than a launched Grinder.")]
    [SerializeField] private float autoGrindSeconds = 1.5f;
    [SerializeField] private float autoLatchRange = 6f;
    [SerializeField] private float autoLatchCooldown = 5f;

    [Header("Charge")]
    [SerializeField] private float maxCharge = 100f;
    [SerializeField] private float chargePerErase = 12f;
    [SerializeField] private float chargePerSecond = 1.5f;
    [SerializeField] private float launchCost = 30f;
    [SerializeField] private float launchRange = 45f;

    [SerializeField] private GameObject shavingPrefab;

    private State state;
    private Vector3 velocity;
    private Transform targetTransform;
    private PencilEnemy targetPencil;
    private BrokenPencilHalf targetHalf;
    private float grindUntil;
    private float nextAutoLatch;
    private float nextShaving;
    private bool launched;
    private Camera cam;

    public float Charge { get; private set; } = 50f;
    public float Shavings { get; private set; }
    /// <summary>Feature 9 upgrade: Grinder speed.</summary>
    public float SpeedMultiplier { get; set; } = 1f;

    private void Awake()
    {
        Instance = this;
        cam = Camera.main;
    }

    private void OnEnable()
    {
        GraphitePatch.Erased += OnPatchErased;
    }

    private void OnDisable()
    {
        GraphitePatch.Erased -= OnPatchErased;
    }

    private void OnPatchErased(GraphitePatch patch)
    {
        Charge = Mathf.Min(maxCharge, Charge + chargePerErase);
    }

    public bool TrySpendShavings(float amount)
    {
        if (Shavings < amount)
        {
            return false;
        }
        Shavings -= amount;
        return true;
    }

    public void AddShavings(float amount) => Shavings += amount;

    private void Update()
    {
        Transform player = GameManager.Instance != null ? GameManager.Instance.PlayerTransform : null;
        if (player == null)
        {
            return;
        }

        Charge = Mathf.Min(maxCharge, Charge + chargePerSecond * Time.deltaTime);
        HUD.Instance?.GetBar("grinder", new Color(0.45f, 0.65f, 0.95f))
            .Set(Charge / maxCharge, $"Grinder {Charge:0}%  (Q: launch, {launchCost:0}%)");
        HUD.Instance?.SetStat("shavings", $"Shavings: {Mathf.FloorToInt(Shavings)}");

        // Prying out an impaled Stabber always takes priority.
        if (StabberAI.CurrentImpaler != null && state != State.Grinding && targetPencil == null)
        {
            Latch(StabberAI.CurrentImpaler.GetComponent<PencilEnemy>(), null, true);
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.qKey.wasPressedThisFrame && !DialogueRunner.MenuOpen)
        {
            TryLaunch();
        }

        switch (state)
        {
            case State.Follow:
                Follow(player);
                TryAutoLatch();
                break;
            case State.Flying:
                FlyToTarget();
                break;
            case State.Grinding:
                Grind();
                break;
            case State.Returning:
                Follow(player);
                if (Vector3.Distance(transform.position, FollowPoint(player)) < 1f)
                {
                    state = State.Follow;
                }
                break;
        }

        if (model != null)
        {
            float spin = state == State.Grinding ? 900f : 60f;
            model.Rotate(0f, 0f, spin * Time.deltaTime, Space.Self);
        }
    }

    private Vector3 FollowPoint(Transform player)
    {
        Vector3 forward = cam != null ? Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized : Vector3.forward;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        return player.position + right * followOffset.x + Vector3.up * (followOffset.y + Mathf.Sin(Time.time * 3f) * 0.15f) +
               forward * followOffset.z;
    }

    private void Follow(Transform player)
    {
        transform.position = Vector3.SmoothDamp(transform.position, FollowPoint(player), ref velocity, followSmoothTime / SpeedMultiplier);
        Vector3 look = Vector3.ProjectOnPlane(velocity, Vector3.up);
        if (look.sqrMagnitude > 0.5f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), Time.deltaTime * 5f);
        }
    }

    private void TryAutoLatch()
    {
        if (Time.time < nextAutoLatch)
        {
            return;
        }
        // Snapped halves first (free Shavings), then any pencil that strays close.
        foreach (BrokenPencilHalf half in BrokenPencilHalf.All)
        {
            if (half != null && Vector3.Distance(half.transform.position, transform.position) < autoLatchRange * 1.5f)
            {
                Latch(null, half, false);
                return;
            }
        }
        foreach (PencilEnemy pencil in PencilEnemy.All)
        {
            if (pencil != null && !pencil.IsDead && Vector3.Distance(pencil.RamTarget.position, transform.position) < autoLatchRange)
            {
                Latch(pencil, null, false);
                return;
            }
        }
    }

    private void TryLaunch()
    {
        if (Charge < launchCost)
        {
            HUD.Instance?.Toast($"The Grinder needs {launchCost:0}% charge. Erasing scribbles charges it.");
            return;
        }
        PencilEnemy best = null;
        float bestScore = float.MaxValue;
        Ray aim = cam.ScreenPointToRay(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f));
        foreach (PencilEnemy pencil in PencilEnemy.All)
        {
            if (pencil == null || pencil.IsDead)
            {
                continue;
            }
            Vector3 to = pencil.RamTarget.position - aim.origin;
            float along = Vector3.Dot(to, aim.direction);
            if (along < 0f || along > launchRange)
            {
                continue;
            }
            float off = Vector3.Cross(aim.direction, to).magnitude; // distance from the aim ray
            float score = off / Mathf.Max(1f, along * 0.25f);
            if (off < 4f + along * 0.15f && score < bestScore)
            {
                bestScore = score;
                best = pencil;
            }
        }
        if (best == null)
        {
            HUD.Instance?.Toast("Aim at a pencil first. The Grinder needs a target.");
            return;
        }
        Charge -= launchCost;
        Latch(best, null, true);
        HUD.Instance?.Toast("Grinder dispatched.", 1f);
    }

    private void Latch(PencilEnemy pencil, BrokenPencilHalf half, bool isLaunch)
    {
        launched = isLaunch;
        targetPencil = pencil;
        targetHalf = half;
        targetTransform = pencil != null ? pencil.RamTarget : half != null ? half.transform : null;
        state = targetTransform != null ? State.Flying : State.Returning;
    }

    private Vector3 GrindPoint()
    {
        if (targetPencil != null)
        {
            return targetPencil.TipPosition;
        }
        return targetTransform != null ? targetTransform.position + Vector3.up * 0.4f : transform.position;
    }

    private void FlyToTarget()
    {
        if (targetTransform == null)
        {
            Release();
            return;
        }
        Vector3 point = GrindPoint();
        transform.position = Vector3.MoveTowards(transform.position, point, flySpeed * SpeedMultiplier * Time.deltaTime);
        Vector3 dir = point - transform.position;
        if (dir.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.LookRotation(dir);
        }
        if (dir.magnitude < 0.6f)
        {
            state = State.Grinding;
            grindUntil = Time.time + (launched || targetHalf != null ? grindSeconds : autoGrindSeconds);
            if (targetPencil != null)
            {
                StabberAI stabber = targetPencil.GetComponent<StabberAI>();
                if (stabber != null && stabber.IsImpaling)
                {
                    stabber.Release(Vector3.up);
                    HUD.Instance?.Toast("The Grinder pried the Stabber out of you.", 1.5f);
                }
            }
        }
    }

    private void Grind()
    {
        if (targetTransform == null || Time.time >= grindUntil)
        {
            Release();
            return;
        }
        transform.position = GrindPoint();
        float amount = grindRate * SpeedMultiplier * Time.deltaTime;
        float ground = 0f;
        if (targetPencil != null)
        {
            if (targetPencil.IsDead)
            {
                Release();
                return;
            }
            targetPencil.Disable(0.25f);
            ground = Mathf.Min(amount, targetPencil.Length);
            targetPencil.LoseLength(ground);
        }
        else if (targetHalf != null)
        {
            ground = targetHalf.Grind(amount * 2f);
        }
        Shavings += ground * shavingsPerLength;

        if (shavingPrefab != null && Time.time >= nextShaving)
        {
            nextShaving = Time.time + 0.12f;
            GameObject curl = Instantiate(shavingPrefab, transform.position, Random.rotation);
            if (curl.TryGetComponent(out Rigidbody rb))
            {
                rb.AddForce(Random.insideUnitSphere * 2f + Vector3.up * 2f, ForceMode.VelocityChange);
            }
            Destroy(curl, 3f);
        }
    }

    private void Release()
    {
        targetPencil = null;
        targetHalf = null;
        targetTransform = null;
        state = State.Returning;
        nextAutoLatch = Time.time + autoLatchCooldown;
    }
}
