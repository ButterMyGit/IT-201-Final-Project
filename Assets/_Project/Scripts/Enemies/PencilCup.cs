using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// A zone's pencil spawner: a pencil cup that keeps sending pencils out while the eraser is
/// nearby. Ram it (or shoot it) until it breaks to stop the spawns.
/// </summary>
public class PencilCup : MonoBehaviour, IRammable
{
    public static readonly List<PencilCup> All = new List<PencilCup>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        All.Clear();
    }

    [SerializeField] private GameObject[] spawnPrefabs;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private float spawnInterval = 9f;
    [SerializeField] private int maxAlive = 4;
    [SerializeField] private int initialBurst = 1;
    [SerializeField] private float health = 140f;
    [SerializeField] private float activationRadius = 55f;
    [SerializeField] private float leashRadius = 45f;
    [Tooltip("Hits weaker than this barely scratch the cup.")]
    [SerializeField] private float armor = 8f;
    [SerializeField] private Transform visuals;

    private readonly List<PencilEnemy> alive = new List<PencilEnemy>();
    private float nextSpawn;
    private bool burstDone;
    private float maxHealth;
    private Vector3 visualsBase;

    public bool IsBroken { get; private set; }
    public float HealthFraction => maxHealth <= 0f ? 0f : health / maxHealth;
    public Transform RamTarget => transform;
    public IReadOnlyList<PencilEnemy> Alive => alive;
    /// <summary>When set (by a Zone), the cup only spawns while this returns true.</summary>
    public Func<bool> ActiveCheck { get; set; }

    public event Action<PencilCup> Broken;
    public event Action<PencilEnemy> Spawned;

    private void OnEnable() => All.Add(this);

    private void OnDisable() => All.Remove(this);

    private void Awake()
    {
        maxHealth = health;
        if (visuals != null)
        {
            visualsBase = visuals.localPosition;
        }
    }

    private void Update()
    {
        if (visuals != null)
        {
            visuals.localPosition = Vector3.Lerp(visuals.localPosition, visualsBase, Time.deltaTime * 10f);
        }
        if (IsBroken)
        {
            return;
        }

        alive.RemoveAll(p => p == null);
        if (!IsActive())
        {
            return;
        }

        if (!burstDone)
        {
            burstDone = true;
            for (int i = 0; i < initialBurst; i++)
            {
                Spawn();
            }
            nextSpawn = Time.time + spawnInterval;
        }
        else if (Time.time >= nextSpawn && alive.Count < maxAlive)
        {
            nextSpawn = Time.time + spawnInterval;
            Spawn();
        }
    }

    private bool IsActive()
    {
        if (ActiveCheck != null)
        {
            return ActiveCheck();
        }
        Transform player = GameManager.Instance != null ? GameManager.Instance.PlayerTransform : null;
        return player != null && Vector3.Distance(player.position, transform.position) < activationRadius;
    }

    private void Spawn()
    {
        if (spawnPrefabs == null || spawnPrefabs.Length == 0)
        {
            return;
        }
        GameObject prefab = spawnPrefabs[UnityEngine.Random.Range(0, spawnPrefabs.Length)];
        Vector3 origin = spawnPoint != null ? spawnPoint.position : transform.position;
        Vector3 offset = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward * 5f;
        Vector3 position = origin + offset;
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, 8f, NavMesh.AllAreas))
        {
            position = hit.position;
        }

        GameObject spawned = Instantiate(prefab, position, Quaternion.LookRotation(offset.normalized, Vector3.up));
        if (spawned.TryGetComponent(out JabberAI ai))
        {
            ai.Home = transform.position;
            ai.LeashRadius = leashRadius;
        }
        if (spawned.TryGetComponent(out StabberAI stabber))
        {
            stabber.Home = transform.position;
        }
        if (spawned.TryGetComponent(out PencilEnemy enemy))
        {
            alive.Add(enemy);
            Spawned?.Invoke(enemy);
        }
    }

    public bool TakeRam(float damage, HitZone zone, Vector3 hitPoint, Vector3 hitDirection, GameObject source)
    {
        if (IsBroken)
        {
            return false;
        }
        float effective = Mathf.Max(0f, damage - armor);
        if (zone == HitZone.Projectile)
        {
            effective = damage * 0.5f;
        }
        health -= effective;
        if (visuals != null)
        {
            visuals.localPosition = visualsBase + hitDirection.normalized * 0.25f;
        }
        if (health <= 0f)
        {
            Break();
        }
        else if (effective > 0f)
        {
            HUD.Instance?.Toast($"The pencil cup cracks. {HealthFraction * 100f:0}% left.", 1.2f);
        }
        return true;
    }

    private void Break()
    {
        IsBroken = true;
        health = 0f;
        HUD.Instance?.Toast("Pencil cup broken. No more pencils from that one.", 3f);
        if (visuals != null)
        {
            // Scatter the cup pieces.
            var pieces = new List<Transform>();
            foreach (Transform child in visuals)
            {
                pieces.Add(child);
            }
            foreach (Transform piece in pieces)
            {
                piece.SetParent(null, true);
                var col = piece.gameObject.AddComponent<BoxCollider>();
                col.size = Vector3.one;
                var rb = piece.gameObject.AddComponent<Rigidbody>();
                rb.AddForce((UnityEngine.Random.insideUnitSphere + Vector3.up) * 6f, ForceMode.VelocityChange);
                Destroy(piece.gameObject, 10f);
            }
        }
        foreach (Collider c in GetComponents<Collider>())
        {
            c.enabled = false;
        }
        Broken?.Invoke(this);
    }
}
