using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Feature 7 (Progression, core): lock-and-key zones. A zone is cleared when its pencil-cup
/// spawner is smashed, its captain is snapped and its leftover scribbles are erased. Clearing
/// it lowers the ruler bridge to the next zone. Clearing the last zone (General Click) wins.
/// </summary>
public class Zone : MonoBehaviour
{
    public static readonly List<Zone> All = new List<Zone>();
    public static Zone Current { get; private set; }

    public static event Action<Zone> AnyEntered;
    public static event Action<Zone> AnyCleared;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        All.Clear();
        Current = null;
        AnyEntered = null;
        AnyCleared = null;
    }

    [SerializeField] private int number = 1;
    [SerializeField] private string zoneName = "The Homework Margin";
    [SerializeField] private float minZ = -125f;
    [SerializeField] private float maxZ = -45f;
    [SerializeField] private PencilCup spawner;
    [SerializeField] private PencilEnemy captain;
    [SerializeField] private RulerBridge exitBridge;
    [SerializeField] private Transform checkpoint;
    [SerializeField] private bool isFinalZone;

    private bool entered;
    private bool captainDown;

    public int Number => number;
    public string ZoneName => zoneName;
    public bool IsCleared { get; private set; }
    public bool IsFinalZone => isFinalZone;
    public PencilCup Spawner => spawner;
    public PencilEnemy Captain => captain;
    public bool SpawnerBroken => spawner == null || spawner.IsBroken;
    public bool CaptainDown => captainDown;
    /// <summary>Graphite scribbles currently on this zone (maintained by the scribble patches).</summary>
    public int ScribbleCount { get; set; }
    public float EnteredAt { get; private set; }
    public float ClearedAt { get; private set; }

    public event Action<Zone> Entered;
    public event Action<Zone> Cleared;

    private void OnEnable() => All.Add(this);

    private void OnDisable() => All.Remove(this);

    private void Start()
    {
        if (spawner != null)
        {
            spawner.ActiveCheck = () => entered && !IsCleared;
        }
        if (captain != null)
        {
            captain.Snapped += _ => captainDown = true;
        }
        else
        {
            captainDown = true;
        }
    }

    public bool Contains(Vector3 position) => position.z >= minZ && position.z < maxZ;

    private void Update()
    {
        Transform player = GameManager.Instance != null ? GameManager.Instance.PlayerTransform : null;
        if (player == null)
        {
            return;
        }

        if (Contains(player.position) && Current != this)
        {
            Current = this;
            if (!entered)
            {
                entered = true;
                EnteredAt = Time.time;
                if (checkpoint != null)
                {
                    GameManager.Instance.SetCheckpoint(checkpoint.position, checkpoint.rotation);
                }
                HUD.Instance?.Toast($"ZONE {number}: {zoneName.ToUpper()}", 3f);
                Entered?.Invoke(this);
                AnyEntered?.Invoke(this);
            }
        }

        if (!IsCleared && entered && SpawnerBroken && captainDown && ScribbleCount <= 0)
        {
            Clear();
        }

        if (Current == this)
        {
            HUD.Instance?.SetStat("zone", $"Zone {number}: {zoneName}");
            HUD.Instance?.SetStat("objectives", IsCleared
                ? "Zone cleared!"
                : $"Cup {(SpawnerBroken ? "SMASHED" : $"{spawner.HealthFraction * 100f:0}%")} · " +
                  $"{(captain is GeneralClick boss ? $"General Click {(captainDown ? "DOWN" : $"{boss.SnapsTaken}/{boss.SnapsNeeded} snaps")}" : $"Captain {(captainDown ? "DOWN" : "up")}")} · " +
                  $"Scribbles {ScribbleCount}");
        }
    }

    private void Clear()
    {
        IsCleared = true;
        ClearedAt = Time.time;
        Cleared?.Invoke(this);
        AnyCleared?.Invoke(this);

        if (isFinalZone)
        {
            GameManager.Instance?.Win("You cleared all three zones and snapped General Click's lead three times.");
            return;
        }
        if (exitBridge != null)
        {
            exitBridge.Lower();
        }
        HUD.Instance?.Toast($"ZONE {number} CLEARED! The ruler bridge is lowering...", 4f);
    }
}
