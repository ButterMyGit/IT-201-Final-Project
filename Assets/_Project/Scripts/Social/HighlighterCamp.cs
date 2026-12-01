using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Feature 15 (Social, additional): Highlighter trust. Erasing scribbles near the Twins' camp and
/// friendly dialogue raise trust; ramming them or being rude lowers it. Trusted (70+): they
/// highlight every pencil with a marker and Stapleton gives their friends' discount. Hostile
/// (20 or less): they leave camp and ram the eraser until it wins them back.
/// </summary>
[RequireComponent(typeof(NPC))]
public class HighlighterCamp : MonoBehaviour
{
    public static HighlighterCamp Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    [SerializeField] private float trust = 50f;
    [SerializeField] private float campRadius = 32f;
    [SerializeField] private float trustPerErase = 4f;
    [SerializeField] private float trustPerDialogue = 10f;
    [SerializeField] private float trustPerRam = 20f;
    [SerializeField] private float friendlyAt = 70f;
    [SerializeField] private float hostileAt = 20f;
    [SerializeField] private float discount = 0.25f;
    [SerializeField] private GameObject markerPrefab;

    [Header("Hostile")]
    [SerializeField] private float chaseSpeed = 6.5f;
    [SerializeField] private float rammingDamage = 6f;
    [SerializeField] private float ramCooldown = 1.5f;

    private NPC npc;
    private Vector3 campPosition;
    private float nextRam;
    private readonly Dictionary<PencilEnemy, GameObject> markers = new Dictionary<PencilEnemy, GameObject>();

    public float Trust => trust;
    public bool IsFriendly => trust >= friendlyAt;
    public bool IsHostile { get; private set; }

    private void Awake()
    {
        Instance = this;
        npc = GetComponent<NPC>();
        campPosition = transform.position;
    }

    private void OnEnable()
    {
        GraphitePatch.Erased += OnPatchErased;
        DialogueRunner.ActionTriggered += OnDialogueAction;
    }

    private void OnDisable()
    {
        GraphitePatch.Erased -= OnPatchErased;
        DialogueRunner.ActionTriggered -= OnDialogueAction;
        ShopKeeper.PriceMultiplier = 1f;
    }

    private void OnPatchErased(GraphitePatch patch)
    {
        if (Vector3.Distance(patch.transform.position, campPosition) < campRadius)
        {
            ChangeTrust(trustPerErase, "You tidied near the Highlighters' camp");
        }
    }

    private void OnDialogueAction(DialogueAction action, NPC speaker)
    {
        if (speaker != npc)
        {
            return;
        }
        if (action == DialogueAction.TrustUp)
        {
            ChangeTrust(trustPerDialogue, null);
        }
        else if (action == DialogueAction.TrustDown)
        {
            ChangeTrust(-trustPerDialogue, null);
        }
    }

    /// <summary>Called by a Highlighter twin when the eraser rams it.</summary>
    public void OnRammed()
    {
        ChangeTrust(-trustPerRam, "The Highlighters noticed that");
    }

    public void ChangeTrust(float delta, string reason)
    {
        bool wasFriendly = IsFriendly;
        trust = Mathf.Clamp(trust + delta, 0f, 100f);
        if (!string.IsNullOrEmpty(reason))
        {
            HUD.Instance?.Toast($"{reason} (trust {(delta >= 0 ? "+" : "")}{delta:0})", 1.5f);
        }

        if (!IsHostile && trust <= hostileAt)
        {
            IsHostile = true;
            HUD.Instance?.Toast("The Highlighter Twins are now hostile. Erasing near their camp might win them back.", 3f);
        }
        else if (IsHostile && trust >= hostileAt + 15f)
        {
            IsHostile = false;
            HUD.Instance?.Toast("The Highlighter Twins have lost interest and gone home.", 2.5f);
        }
        if (!wasFriendly && IsFriendly)
        {
            HUD.Instance?.Toast("The Highlighter Twins trust you. Pencils are now highlighted, and Stapleton gives you their discount.", 3.5f);
        }
    }

    private void Update()
    {
        ShopKeeper.PriceMultiplier = IsFriendly ? 1f - discount : 1f;
        HUD.Instance?.GetBar("trust", new Color(1f, 0.9f, 0.2f))
            .Set(trust / 100f, $"Highlighter trust {trust:0}{(IsFriendly ? " (friends)" : IsHostile ? " (hostile)" : "")}");

        UpdateMarkers();
        UpdateHostility();
    }

    private void UpdateMarkers()
    {
        // Friendly: a bright highlighter marker floats over every pencil.
        foreach (PencilEnemy pencil in PencilEnemy.All)
        {
            if (pencil == null)
            {
                continue;
            }
            bool has = markers.TryGetValue(pencil, out GameObject marker) && marker != null;
            if (IsFriendly && !has && markerPrefab != null)
            {
                marker = Instantiate(markerPrefab, pencil.transform);
                marker.transform.localPosition = Vector3.up * (3f + pencil.Body.lossyScale.x * 1.5f);
                markers[pencil] = marker;
            }
            else if (!IsFriendly && has)
            {
                Destroy(marker);
                markers.Remove(pencil);
            }
        }
        foreach (GameObject marker in markers.Values)
        {
            if (marker != null)
            {
                marker.transform.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
            }
        }
    }

    private void UpdateHostility()
    {
        Transform player = GameManager.Instance != null ? GameManager.Instance.PlayerTransform : null;
        Vector3 goal = campPosition;
        if (IsHostile && player != null && Vector3.Distance(player.position, campPosition) < campRadius * 2.5f)
        {
            goal = player.position;
        }
        Vector3 to = goal - transform.position;
        to.y = 0f;
        if (to.magnitude > 1.5f)
        {
            Vector3 step = to.normalized * Mathf.Min(to.magnitude, (IsHostile ? chaseSpeed : 3f) * Time.deltaTime);
            Vector3 next = transform.position + step;
            if (Physics.Raycast(next + Vector3.up * 10f, Vector3.down, out RaycastHit hit, 30f, LayerMask.GetMask("Ground")))
            {
                next.y = hit.point.y;
            }
            transform.position = next;
        }

        if (IsHostile && player != null && Time.time >= nextRam && Vector3.Distance(player.position, transform.position) < 3f)
        {
            nextRam = Time.time + ramCooldown;
            if (player.TryGetComponent(out EraserRubber rubber))
            {
                rubber.Hit(rammingDamage, "highlighted (rammed by a Highlighter)");
            }
            if (player.TryGetComponent(out Rigidbody body))
            {
                body.AddForce((player.position - transform.position).normalized * 8f + Vector3.up * 2f, ForceMode.VelocityChange);
            }
        }
    }
}
