using System;
using UnityEngine;

/// <summary>
/// The boss: a mechanical pencil that regenerates its lead. Snapping its tip only stops it for
/// a few seconds (*click*), and a full snap just costs it a lead. It takes three full snaps to
/// break General Click for good. Periodically calls in Jabbers.
/// </summary>
public class GeneralClick : PencilEnemy
{
    public static event Action Defeated;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Defeated = null;
    }

    [Header("Boss")]
    [SerializeField] private int snapsNeeded = 3;
    [SerializeField] private float leadRegrowSeconds = 4f;
    [SerializeField] private GameObject minionPrefab;
    [SerializeField] private float summonInterval = 15f;
    [SerializeField] private int maxMinions = 3;
    [SerializeField] private float summonRange = 40f;

    private float regrowAt = -1f;
    private float nextSummon;
    private int aliveMinions;

    public int SnapsTaken { get; private set; }
    public int SnapsNeeded => snapsNeeded;

    public override string DisplayName => "General Click";

    protected override void Awake()
    {
        base.Awake();
        nextSummon = Time.time + summonInterval;
    }

    private void Update()
    {
        if (regrowAt > 0f && Time.time >= regrowAt)
        {
            regrowAt = -1f;
            RestoreTip();
            HUD.Instance?.Toast("Click. General Click advanced a fresh lead.");
        }

        Transform player = GameManager.Instance != null ? GameManager.Instance.PlayerTransform : null;
        if (player != null && minionPrefab != null && Time.time >= nextSummon && aliveMinions < maxMinions &&
            Vector3.Distance(player.position, transform.position) < summonRange)
        {
            nextSummon = Time.time + summonInterval;
            SummonMinion();
        }
    }

    protected override void SnapTip(float damage)
    {
        base.SnapTip(damage);
        regrowAt = Time.time + leadRegrowSeconds;
    }

    protected override void FullSnap(Vector3 hitDirection)
    {
        if (IsDead)
        {
            return;
        }
        SnapsTaken++;
        if (SnapsTaken >= snapsNeeded)
        {
            HUD.Instance?.Toast("General Click is out of lead. He did not plan for that.", 4f);
            Defeated?.Invoke();
            base.FullSnap(hitDirection);
            return;
        }

        // Not yet: he clicks out fresh lead and is back to full length.
        HUD.Instance?.Toast($"Lead snapped. {SnapsTaken} of {snapsNeeded}. He clicks out more.", 3f);
        Length = MaxLength;
        regrowAt = Time.time + leadRegrowSeconds * 0.5f;
        UpdateVisual();
    }

    private void SummonMinion()
    {
        Vector3 offset = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward * 6f;
        GameObject minion = Instantiate(minionPrefab, transform.position + offset, transform.rotation);
        aliveMinions++;
        if (minion.TryGetComponent(out PencilEnemy enemy))
        {
            enemy.Snapped += _ => aliveMinions--;
        }
        if (minion.TryGetComponent(out JabberAI ai))
        {
            ai.Home = transform.position;
        }
        HUD.Instance?.Toast("General Click calls for backup. Middle management.");
    }
}
