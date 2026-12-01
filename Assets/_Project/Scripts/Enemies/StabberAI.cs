using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Feature 5 (Tactical, core): impale and break free. Stabbers rise high, hover over the eraser,
/// drop a shadow warning, then dive tip-first. A hit wedges them in with a FixedJoint
/// (10 damage, then 3 Rubber per second). Tumbling hard past the joint's break torque throws
/// them off; the Grinder can also pry them out. A Stabber that misses gets stuck in the desk.
/// </summary>
[RequireComponent(typeof(NavMeshAgent), typeof(PencilEnemy))]
public class StabberAI : MonoBehaviour
{
    private enum State
    {
        Patrol,
        Track,
        Warn,
        Dive,
        Stuck,
        Impaling,
        Thrown,
    }

    public static StabberAI CurrentImpaler { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        CurrentImpaler = null;
    }

    [SerializeField] private float cruiseHeight = 7f;
    [SerializeField] private float sightRange = 26f;
    [SerializeField] private float leashRadius = 45f;
    [SerializeField] private float patrolSpeed = 3f;
    [SerializeField] private float trackSpeed = 7f;
    [SerializeField] private float warnTime = 1.1f;
    [SerializeField] private float diveTime = 0.35f;
    [SerializeField] private float stuckTime = 1.8f;
    [SerializeField] private float diveCooldown = 2.5f;

    [Header("Impale")]
    [SerializeField] private float impactDamage = 10f;
    [SerializeField] private float drainPerSecond = 3f;
    [SerializeField] private float breakTorque = 60f;
    [SerializeField] private float breakForce = 250f;
    [Tooltip("Fallback: the eraser spinning faster than this (rad/s) also throws the Stabber off.")]
    [SerializeField] private float throwOffSpin = 9f;
    [SerializeField] private GameObject shadowMarkerPrefab;

    private NavMeshAgent agent;
    private PencilEnemy pencil;
    private PencilHover hover;
    private Rigidbody rootBody;
    private State state;
    private float stateUntil;
    private float nextDiveAt;
    private Vector3 diveTarget;
    private GameObject marker;
    private FixedJoint joint;
    private EraserRubber victim;
    private float halfLength;
    private float baseHover;

    public Vector3 Home { get; set; }
    public bool IsImpaling => state == State.Impaling;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        pencil = GetComponent<PencilEnemy>();
        hover = GetComponent<PencilHover>();
        rootBody = GetComponent<Rigidbody>();
        agent.updateRotation = false;
        Home = transform.position;
        baseHover = hover.HoverHeight;
        hover.HoverHeight = cruiseHeight;
    }

    private void Start()
    {
        halfLength = Vector3.Distance(pencil.TipPosition, pencil.Body.position);
    }

    private void OnDestroy()
    {
        if (marker != null)
        {
            Destroy(marker);
        }
        if (CurrentImpaler == this)
        {
            CurrentImpaler = null;
        }
    }

    private void Update()
    {
        Transform player = GameManager.Instance != null ? GameManager.Instance.PlayerTransform : null;
        if (player == null)
        {
            return;
        }

        switch (state)
        {
            case State.Patrol:
            case State.Track:
                UpdateHunting(player);
                break;
            case State.Warn:
                UpdateWarning();
                break;
            case State.Dive:
                UpdateDive();
                break;
            case State.Stuck:
                if (Time.time >= stateUntil)
                {
                    Rise();
                }
                break;
            case State.Impaling:
                UpdateImpaling();
                break;
            case State.Thrown:
                if (Time.time >= stateUntil && rootBody.linearVelocity.magnitude < 1.5f)
                {
                    Recover();
                }
                break;
        }
    }

    private void UpdateHunting(Transform player)
    {
        if (!agent.enabled || !agent.isOnNavMesh)
        {
            return;
        }
        if (pencil.IsDisabled)
        {
            agent.isStopped = true;
            return;
        }
        agent.isStopped = false;
        hover.HoverHeight = Mathf.MoveTowards(hover.HoverHeight, cruiseHeight, Time.deltaTime * 6f);

        Vector3 flat = player.position - transform.position;
        flat.y = 0f;
        bool inLeash = Vector3.Distance(Home, player.position) < leashRadius;
        if (flat.magnitude < sightRange && inLeash)
        {
            state = State.Track;
            agent.speed = trackSpeed;
            agent.SetDestination(player.position);
            Face(flat);
            if (flat.magnitude < 3f && Time.time >= nextDiveAt && pencil.CanStab)
            {
                StartWarning(player.position);
            }
        }
        else
        {
            state = State.Patrol;
            agent.speed = patrolSpeed;
            if (!agent.pathPending && agent.remainingDistance < 1.5f)
            {
                Vector2 r = Random.insideUnitCircle * 14f;
                if (NavMesh.SamplePosition(Home + new Vector3(r.x, 0f, r.y), out NavMeshHit hit, 6f, NavMesh.AllAreas))
                {
                    agent.SetDestination(hit.position);
                }
            }
            Face(agent.velocity);
        }
    }

    private void StartWarning(Vector3 target)
    {
        state = State.Warn;
        stateUntil = Time.time + warnTime;
        diveTarget = target;
        agent.isStopped = true;
        if (shadowMarkerPrefab != null)
        {
            Vector3 ground = target;
            if (Physics.Raycast(target + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 20f, LayerMask.GetMask("Ground")))
            {
                ground = hit.point;
            }
            marker = Instantiate(shadowMarkerPrefab, ground + Vector3.up * 0.05f, Quaternion.identity);
            marker.transform.localScale = new Vector3(0.5f, 1f, 0.5f);
        }
    }

    private void UpdateWarning()
    {
        // Slide over the target point and point the tip down while the shadow grows.
        float t = 1f - (stateUntil - Time.time) / warnTime;
        agent.Move((new Vector3(diveTarget.x, transform.position.y, diveTarget.z) - transform.position) * Mathf.Min(1f, Time.deltaTime * 6f));
        hover.ExtraPitch = Mathf.Lerp(0f, 90f, t);
        if (marker != null)
        {
            float s = Mathf.Lerp(0.5f, 2.6f, t);
            marker.transform.localScale = new Vector3(s, 1f, s);
        }
        if (Time.time >= stateUntil)
        {
            state = State.Dive;
            stateUntil = Time.time + diveTime;
        }
    }

    private void UpdateDive()
    {
        float t = 1f - (stateUntil - Time.time) / diveTime;
        hover.ExtraPitch = 90f;
        hover.HoverHeight = Mathf.Lerp(cruiseHeight, halfLength - 0.35f, t * t);

        Collider[] hits = Physics.OverlapSphere(pencil.TipPosition, 0.9f, LayerMask.GetMask("Player"), QueryTriggerInteraction.Ignore);
        foreach (Collider hit in hits)
        {
            EraserRubber rubber = hit.GetComponentInParent<EraserRubber>();
            if (rubber != null && CurrentImpaler == null)
            {
                Impale(rubber);
                return;
            }
        }

        if (Time.time >= stateUntil)
        {
            // Missed: the tip is stuck in the desk. Free hits for the eraser!
            ClearMarker();
            state = State.Stuck;
            stateUntil = Time.time + stuckTime;
            HUD.Instance?.Toast("The Stabber missed and is stuck in the desk. Ram it while it thinks about that.", 1.5f);
        }
    }

    private void Impale(EraserRubber rubber)
    {
        ClearMarker();
        victim = rubber;
        CurrentImpaler = this;
        state = State.Impaling;

        agent.enabled = false;
        hover.enabled = false;

        // Wedge the tip into the top of the eraser before welding it on.
        Bounds target = rubber.GetComponent<Collider>().bounds;
        Vector3 wedgePoint = new Vector3(target.center.x, target.max.y - 0.15f, target.center.z);
        transform.position += wedgePoint - pencil.TipPosition;
        rootBody.position = transform.position;
        rootBody.isKinematic = false;
        rootBody.mass = 0.08f;
        rootBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        joint = gameObject.AddComponent<FixedJoint>();
        joint.connectedBody = rubber.GetComponent<Rigidbody>();
        joint.breakTorque = breakTorque;
        joint.breakForce = breakForce;
        joint.enableCollision = false;

        rubber.Hit(impactDamage, "impaled by a Stabber");
        HUD.Instance?.Toast("You have been impaled. Tumble Dash (Space) to shake it off, or send the Grinder (Q).", 3f);
    }

    private void UpdateImpaling()
    {
        if (joint == null || victim == null)
        {
            Release(Vector3.up);
            return;
        }
        victim.Drain(drainPerSecond * Time.deltaTime, "impaled");

        Rigidbody victimBody = joint.connectedBody;
        if (victimBody != null && victimBody.angularVelocity.magnitude > throwOffSpin)
        {
            Release(victimBody.angularVelocity.normalized);
        }
    }

    private void OnJointBreak(float force)
    {
        joint = null;
        Release(Vector3.up);
    }

    /// <summary>Frees the eraser (broken joint, tumble, or the Grinder prying the Stabber out).</summary>
    public void Release(Vector3 throwDirection)
    {
        if (state != State.Impaling)
        {
            return;
        }
        if (joint != null)
        {
            Destroy(joint);
            joint = null;
        }
        if (CurrentImpaler == this)
        {
            CurrentImpaler = null;
        }
        state = State.Thrown;
        stateUntil = Time.time + 1.2f;
        Vector3 away = victim != null ? (transform.position - victim.transform.position).normalized : Vector3.up;
        rootBody.AddForce((away + Vector3.up) * 6f + throwDirection * 2f, ForceMode.VelocityChange);
        rootBody.AddTorque(Random.insideUnitSphere * 8f, ForceMode.VelocityChange);
        victim = null;
        HUD.Instance?.Toast("Stabber removed.", 1.5f);
    }

    private void Recover()
    {
        rootBody.isKinematic = true;
        rootBody.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        transform.rotation = rootBody.rotation;
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 10f, NavMesh.AllAreas))
        {
            transform.position = hit.position;
        }
        hover.enabled = true;
        agent.enabled = true;
        agent.Warp(transform.position);
        pencil.Disable(1.5f);
        Rise();
    }

    private void Rise()
    {
        hover.ExtraPitch = 0f;
        hover.HoverHeight = baseHover;
        nextDiveAt = Time.time + diveCooldown;
        state = State.Patrol;
    }

    private void ClearMarker()
    {
        if (marker != null)
        {
            Destroy(marker);
            marker = null;
        }
    }

    private void Face(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 300f * Time.deltaTime);
        }
    }
}
