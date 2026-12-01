using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Jabbers (and Colored Pencils, captains, General Click): patrol around home on the NavMesh,
/// chase the eraser when it comes close, wind up (pull back), then jab forward tip-first.
/// </summary>
[RequireComponent(typeof(NavMeshAgent), typeof(PencilEnemy))]
public class JabberAI : MonoBehaviour
{
    private enum State
    {
        Patrol,
        Chase,
        WindUp,
        Jab,
        Recover,
    }

    [Header("Senses")]
    [SerializeField] private float sightRange = 24f;
    [Tooltip("Pencils give up and head home beyond this distance from home.")]
    [SerializeField] private float leashRadius = 45f;
    [SerializeField] private float patrolRadius = 14f;

    [Header("Movement")]
    [SerializeField] private float patrolSpeed = 3f;
    [SerializeField] private float chaseSpeed = 5.5f;
    [SerializeField] private float turnSpeed = 240f;

    [Header("Jab")]
    [Tooltip("Distance from the pencil's center to the eraser at which it starts a jab.")]
    [SerializeField] private float jabRange = 5.5f;
    [SerializeField] private float windUpTime = 0.6f;
    [SerializeField] private float jabTime = 0.25f;
    [SerializeField] private float jabDistance = 4f;
    [SerializeField] private float recoverTime = 1.6f;
    [SerializeField] private float jabDamage = 10f;
    [SerializeField] private float bluntDamage = 3f;
    [SerializeField] private float knockback = 7f;

    private NavMeshAgent agent;
    private PencilEnemy pencil;
    private PencilHover hover;
    private State state;
    private float stateUntil;
    private bool jabLanded;
    private Vector3 jabDirection;

    public Vector3 Home { get; set; }
    public float LeashRadius
    {
        get => leashRadius;
        set => leashRadius = value;
    }
    public float SpeedMultiplier { get; set; } = 1f;
    public bool IsAttacking => state == State.WindUp || state == State.Jab;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        pencil = GetComponent<PencilEnemy>();
        hover = GetComponent<PencilHover>();
        agent.updateRotation = false;
        Home = transform.position;
    }

    private void Update()
    {
        if (!agent.isOnNavMesh)
        {
            return;
        }

        Transform player = GameManager.Instance != null ? GameManager.Instance.PlayerTransform : null;
        if (pencil.IsDisabled || player == null)
        {
            agent.isStopped = true;
            ResetPose();
            return;
        }
        agent.isStopped = false;
        // Allies draw attention: a freed ally that is clearly closer becomes the target.
        player = PickTarget(player);

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        float distance = toPlayer.magnitude;
        bool playerInLeash = Vector3.Distance(Home, player.position) < leashRadius;

        switch (state)
        {
            case State.Patrol:
                agent.speed = patrolSpeed * SpeedMultiplier;
                if (distance < sightRange && playerInLeash)
                {
                    state = State.Chase;
                    break;
                }
                if (!agent.pathPending && agent.remainingDistance < 1.5f)
                {
                    Vector2 r = Random.insideUnitCircle * patrolRadius;
                    TrySetDestination(Home + new Vector3(r.x, 0f, r.y));
                }
                FaceTowards(agent.velocity);
                break;

            case State.Chase:
                agent.speed = chaseSpeed * SpeedMultiplier;
                if (!playerInLeash || distance > sightRange * 1.5f)
                {
                    state = State.Patrol;
                    TrySetDestination(Home);
                    break;
                }
                TrySetDestination(player.position - toPlayer.normalized * (jabRange * 0.7f));
                FaceTowards(toPlayer);
                if (distance < jabRange && FacingDot(toPlayer) > 0.85f)
                {
                    Enter(State.WindUp, windUpTime);
                }
                break;

            case State.WindUp:
                agent.isStopped = true;
                FaceTowards(toPlayer);
                float pull = 1f - (stateUntil - Time.time) / windUpTime;
                hover.ExtraOffset = transform.InverseTransformDirection(-transform.forward) * (pull * 1.2f);
                hover.ExtraPitch = -pull * 6f;
                if (Time.time >= stateUntil)
                {
                    jabLanded = false;
                    jabDirection = transform.forward;
                    Enter(State.Jab, jabTime);
                }
                break;

            case State.Jab:
                agent.isStopped = true;
                agent.Move(jabDirection * (jabDistance / jabTime) * Time.deltaTime);
                hover.ExtraOffset = Vector3.zero;
                hover.ExtraPitch = 0f;
                CheckJabHit();
                if (Time.time >= stateUntil)
                {
                    Enter(State.Recover, recoverTime);
                }
                break;

            case State.Recover:
                agent.isStopped = true;
                if (Time.time >= stateUntil)
                {
                    state = State.Chase;
                }
                break;
        }
    }

    private void CheckJabHit()
    {
        if (jabLanded)
        {
            return;
        }
        Collider[] hits = Physics.OverlapSphere(pencil.TipPosition, 0.7f * pencil.Body.lossyScale.x, LayerMask.GetMask("Player", "Ally"),
            QueryTriggerInteraction.Ignore);
        foreach (Collider hit in hits)
        {
            AllyEraser ally = hit.GetComponentInParent<AllyEraser>();
            if (ally != null)
            {
                if (ally.IsFreed)
                {
                    jabLanded = true;
                    ally.Stagger(jabDirection);
                    return;
                }
                continue;
            }
            EraserRubber rubber = hit.GetComponentInParent<EraserRubber>();
            if (rubber == null)
            {
                continue;
            }
            jabLanded = true;
            rubber.Hit(pencil.CanStab ? jabDamage : bluntDamage, pencil.CanStab ? $"jabbed by a {pencil.DisplayName}" : "bonked");
            if (rubber.TryGetComponent(out Rigidbody body))
            {
                body.AddForce(jabDirection * knockback + Vector3.up * 2f, ForceMode.VelocityChange);
            }
            OnJabLanded(rubber);
            return;
        }
    }

    /// <summary>Hook for subclasses (Stabbers impale instead).</summary>
    protected virtual void OnJabLanded(EraserRubber rubber)
    {
    }

    private Transform PickTarget(Transform player)
    {
        Transform best = player;
        float bestDistance = Vector3.Distance(player.position, transform.position) - 3f; // slight preference for the player
        foreach (AllyEraser ally in AllyEraser.Followers)
        {
            if (ally == null || !ally.IsFreed)
            {
                continue;
            }
            float d = Vector3.Distance(ally.transform.position, transform.position);
            if (d < bestDistance && d < sightRange && Vector3.Distance(Home, ally.transform.position) < LeashRadius)
            {
                bestDistance = d;
                best = ally.transform;
            }
        }
        return best;
    }

    private void Enter(State next, float duration)
    {
        state = next;
        stateUntil = Time.time + duration;
    }

    private void ResetPose()
    {
        if (hover != null)
        {
            hover.ExtraOffset = Vector3.zero;
            hover.ExtraPitch = 0f;
        }
        if (state != State.Patrol)
        {
            state = State.Chase;
        }
    }

    private void TrySetDestination(Vector3 target)
    {
        if (NavMesh.SamplePosition(target, out NavMeshHit hit, 6f, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
        }
    }

    private void FaceTowards(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.01f)
        {
            return;
        }
        Quaternion target = Quaternion.LookRotation(direction.normalized, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
    }

    private float FacingDot(Vector3 direction)
    {
        direction.y = 0f;
        return direction.sqrMagnitude < 0.01f ? 1f : Vector3.Dot(transform.forward, direction.normalized);
    }
}
