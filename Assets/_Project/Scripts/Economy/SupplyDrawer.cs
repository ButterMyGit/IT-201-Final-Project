using UnityEngine;

/// <summary>
/// Feature 10: a desk drawer that keeps one Rubber Bit pickup on top of it and respawns it
/// a while after it is collected.
/// </summary>
public class SupplyDrawer : MonoBehaviour
{
    [SerializeField] private RubberPickup rubberBitPrefab;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private float respawnSeconds = 20f;
    [SerializeField] private float refillAmount = 10f;

    private RubberPickup current;
    private float respawnAt;

    private void Start()
    {
        Spawn();
    }

    private void Update()
    {
        if (current == null && respawnAt > 0f && Time.time >= respawnAt)
        {
            Spawn();
        }
    }

    private void Spawn()
    {
        respawnAt = 0f;
        if (rubberBitPrefab == null)
        {
            return;
        }
        Transform point = spawnPoint != null ? spawnPoint : transform;
        current = Instantiate(rubberBitPrefab, point.position, Quaternion.identity);
        current.Amount = refillAmount;
        current.Collected += _ =>
        {
            current = null;
            respawnAt = Time.time + respawnSeconds;
        };
    }
}
