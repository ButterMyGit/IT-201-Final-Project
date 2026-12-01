using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

/// <summary>
/// Feature 14 (Social, core): a rescued eraser. Up to three follow you; R toggles every ally
/// between "follow" and "hold". Allies ram pencils that come close and, when no pencil is near,
/// erase scribbles around you for free, which keeps the Scribble Meter down.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class AllyEraser : MonoBehaviour, IRammable
{
    public static readonly List<AllyEraser> Followers = new List<AllyEraser>();
    public static bool HoldOrder { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Followers.Clear();
        HoldOrder = false;
        commandFrame = -1;
        introShown = false;
    }

    private static int commandFrame = -1;
    private static bool introShown;

    public const int MaxFollowers = 3;

    [SerializeField] private string allyName = "Gum";
    [SerializeField] private float followDistance = 4f;
    [SerializeField] private float speed = 8f;
    [SerializeField] private float attackRange = 9f;
    [SerializeField] private float ramDamage = 15f;
    [SerializeField] private float ramCooldown = 1.4f;
    [SerializeField] private float warpDistance = 40f;
    [Tooltip("Allies erase scribbles within this distance of the player (or of their hold point).")]
    [SerializeField] private float eraseRadius = 9f;
    [SerializeField] private float eraseCooldown = 1.2f;
    [Tooltip("While pinned, rams on the eraser's body go to this pushpin.")]
    [SerializeField] private PushPin pin;

    private NavMeshAgent agent;
    private PencilEnemy target;
    private float nextRam;
    private float boggedUntil;
    private Vector3 holdPoint;
    private int slot;
    private GraphitePatch scribble;
    private float nextErase;
    private TextMesh holdMarker;

    public bool IsFreed { get; private set; }
    public bool IsFollowing => Followers.Contains(this);
    public string AllyName => allyName;
    public Transform RamTarget => transform;

    /// <summary>Ramming a pinned eraser knocks its pushpin out; freed allies shrug rams off.</summary>
    public bool TakeRam(float damage, HitZone zone, Vector3 hitPoint, Vector3 hitDirection, GameObject source)
    {
        return !IsFreed && pin != null && pin.TakeRam(damage, zone, hitPoint, hitDirection, source);
    }

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.enabled = false;
    }

    private void OnDisable()
    {
        Followers.Remove(this);
    }

    /// <summary>Called when the pushpin pinning this eraser is knocked out.</summary>
    public void Free()
    {
        if (IsFreed)
        {
            return;
        }
        IsFreed = true;
        holdPoint = transform.position;
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 6f, NavMesh.AllAreas))
        {
            transform.position = hit.position;
        }
        agent.enabled = true;
        agent.speed = speed;

        if (Followers.Count < MaxFollowers)
        {
            Followers.Add(this);
            slot = Followers.Count - 1;
            HUD.Instance?.Toast($"{allyName} is free. {Followers.Count} of {MaxFollowers} allies.", 3f);
        }
        else
        {
            HUD.Instance?.Toast($"{allyName} is free, but {MaxFollowers} is your limit. {allyName} will wait here.", 3f);
        }
        if (!introShown)
        {
            introShown = true;
            HUD.Instance?.ShowNotice("You have an ally",
                $"{allyName} follows you and does two jobs:\n" +
                "- Rams any pencil that gets close.\n" +
                "- Erases scribbles near you, for free. That keeps the Scribble Meter down.\n\n" +
                "R  Tell allies to hold here, or to follow you again.\n" +
                "Up to three allies follow you at once.", 12f);
        }
        CreateHoldMarker();
    }

    /// <summary>A small "HOLD" label above the ally while it is holding position.</summary>
    private void CreateHoldMarker()
    {
        var go = new GameObject("HoldMarker");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.up * 1.8f;
        holdMarker = go.AddComponent<TextMesh>();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        holdMarker.font = font;
        go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        holdMarker.text = "HOLD";
        holdMarker.fontSize = 64;
        holdMarker.characterSize = 0.025f;
        holdMarker.anchor = TextAnchor.MiddleCenter;
        holdMarker.color = new Color(1f, 0.85f, 0.3f);
        go.SetActive(false);
    }

    private void LateUpdate()
    {
        if (holdMarker == null)
        {
            return;
        }
        bool show = !IsFollowing || HoldOrder;
        if (holdMarker.gameObject.activeSelf != show)
        {
            holdMarker.gameObject.SetActive(show);
        }
        Camera cam = Camera.main;
        if (show && cam != null)
        {
            holdMarker.transform.rotation = Quaternion.LookRotation(holdMarker.transform.position - cam.transform.position);
        }
    }

    /// <summary>A pencil jabbed this ally: it is knocked off balance for a moment.</summary>
    public void Stagger(Vector3 direction)
    {
        Bog(1.5f);
        if (agent.isOnNavMesh)
        {
            agent.Move(direction.normalized * 1.5f);
        }
    }

    /// <summary>Glue slows allies down too (Feature 3).</summary>
    public void Bog(float seconds)
    {
        boggedUntil = Time.time + seconds;
    }

    private void Update()
    {
        if (!IsFreed || !agent.isOnNavMesh)
        {
            return;
        }
        HandleOrders();
        if (SurfaceZone.At(transform.position) == SurfaceKind.Glue)
        {
            Bog(0.4f); // glue bogs allies too, only once they are on it
        }
        agent.speed = speed * (Time.time < boggedUntil ? 0.35f : 1f);

        Transform player = GameManager.Instance != null ? GameManager.Instance.PlayerTransform : null;
        if (player == null)
        {
            return;
        }

        bool following = IsFollowing && !HoldOrder;
        if (following && Vector3.Distance(transform.position, player.position) > warpDistance)
        {
            Vector3 behind = player.position - player.forward * followDistance;
            if (NavMesh.SamplePosition(behind, out NavMeshHit near, 8f, NavMesh.AllAreas))
            {
                agent.Warp(near.position);
            }
        }

        // Fight: charge the nearest pencil within range of the ally (and not too far from the player).
        if (target == null || target.IsDead || Vector3.Distance(target.RamTarget.position, transform.position) > attackRange * 1.6f)
        {
            target = FindTarget(following ? player.position : holdPoint);
        }

        if (target != null)
        {
            agent.SetDestination(target.RamTarget.position);
            Vector3 to = target.RamTarget.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 8f);
            }
            if (to.magnitude < 2.6f && Time.time >= nextRam)
            {
                nextRam = Time.time + ramCooldown;
                target.TakeRam(ramDamage, HitZone.Side, target.RamTarget.position, to.normalized, gameObject);
            }
            return;
        }

        // No pencil to fight: erase the nearest scribble around the player (or the hold point).
        if (TryErase(following ? player.position : holdPoint))
        {
            return;
        }

        if (following)
        {
            Vector3 right = Vector3.Cross(Vector3.up, player.forward);
            Vector3 spot = player.position - player.forward * followDistance + right * ((slot - 1) * 2.5f);
            agent.SetDestination(spot);
        }
        else
        {
            agent.SetDestination(holdPoint);
        }
    }

    private bool TryErase(Vector3 around)
    {
        if (scribble == null || Vector3.Distance(scribble.transform.position, around) > eraseRadius * 1.3f)
        {
            scribble = GraphitePatch.NearestTo(around, eraseRadius);
        }
        if (scribble == null)
        {
            return false;
        }
        agent.SetDestination(scribble.transform.position);
        Vector3 to = scribble.transform.position - transform.position;
        to.y = 0f;
        if (to.magnitude < 1.6f && Time.time >= nextErase)
        {
            nextErase = Time.time + eraseCooldown;
            scribble.EraseByAlly();
            scribble = null;
        }
        return true;
    }

    private PencilEnemy FindTarget(Vector3 around)
    {
        PencilEnemy best = null;
        float bestDistance = attackRange;
        foreach (PencilEnemy pencil in PencilEnemy.All)
        {
            if (pencil == null || pencil.IsDead)
            {
                continue;
            }
            float d = Vector3.Distance(pencil.RamTarget.position, transform.position);
            if (d < bestDistance && Vector3.Distance(pencil.RamTarget.position, around) < attackRange * 1.5f)
            {
                bestDistance = d;
                best = pencil;
            }
        }
        return best;
    }

    private void HandleOrders()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.rKey.wasPressedThisFrame || DialogueRunner.MenuOpen || commandFrame == Time.frameCount)
        {
            return;
        }
        if (GameManager.Instance != null && GameManager.Instance.IsOver)
        {
            return;
        }
        commandFrame = Time.frameCount;
        SetHold(!HoldOrder);
    }

    /// <summary>Order every follower to hold position (true) or follow (false).</summary>
    public static void SetHold(bool hold)
    {
        HoldOrder = hold;
        foreach (AllyEraser ally in Followers)
        {
            ally.holdPoint = ally.transform.position;
        }
        if (Followers.Count > 0)
        {
            HUD.Instance?.Toast(hold ? "Allies holding position." : "Allies following.", 1.5f);
        }
    }
}
