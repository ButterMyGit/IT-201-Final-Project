using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Phase 0 instantiation demo, attached to the Main Camera.
/// Left click: spawns the Fixed Z prefab a fixed distance in front of the camera at the crosshair
///             and launches it forward (later: Crumb Shot).
/// Right click: raycasts from the crosshair and places a Tape Trap on the surface it hits,
///              but only when that surface is on one of the Spawn Layers (Ground).
/// </summary>
[RequireComponent(typeof(Camera))]
public class ClickSpawner : MonoBehaviour
{
    [Header("Left click: fixed Z-distance instantiation")]
    [SerializeField] private GameObject fixedZPrefab;
    [Tooltip("Distance in front of the camera (camera-space Z) where the object appears.")]
    [SerializeField] private float fixedZDistance = 12f;
    [Tooltip("Speed the spawned object is launched forward with.")]
    [SerializeField] private float launchSpeed = 25f;
    [Tooltip("Seconds before the spawned object is removed.")]
    [SerializeField] private float fixedZLifetime = 10f;
    [Tooltip("Rubber spent per Crumb Shot (Feature 10).")]
    [SerializeField] private float crumbRubberCost = 1f;
    [Tooltip("Half-angle of the Crumb Spread fan (Feature 9 upgrade).")]
    [SerializeField] private float spreadDegrees = 8f;

    [Header("Right click: raycast + LayerMask instantiation")]
    [SerializeField] private GameObject raycastPrefab;
    [Tooltip("Only surfaces on these layers accept a spawn (tick only Ground).")]
    [SerializeField] private LayerMask spawnLayers;
    [SerializeField] private float maxRayDistance = 500f;
    [Tooltip("Layers that stop the ray without spawning anything (tick Player), so right clicking the eraser " +
             "does nothing. Layers in neither mask (crumbs, pencils) are ignored and the ray passes through them.")]
    [SerializeField] private LayerMask blockingLayers;
    [Tooltip("Sink the spawned object slightly into the surface.")]
    [SerializeField] private float sinkDepth = 0.05f;
    [Tooltip("Oldest spawned objects are removed beyond this count. 0 means no limit.")]
    [SerializeField] private int maxRaycastSpawns = 30;

    private Camera cam;
    private bool lockedLastFrame;
    private readonly Queue<GameObject> raycastSpawns = new Queue<GameObject>();

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;
        // Clicks only fire if the cursor was already locked last frame, so the click that
        // re-locks the cursor after Esc doesn't also spawn something.
        bool wasLocked = lockedLastFrame;
        lockedLastFrame = Cursor.lockState == CursorLockMode.Locked;
        if (mouse == null || !wasLocked || !lockedLastFrame || DialogueRunner.MenuOpen)
        {
            return;
        }

        if (mouse.leftButton.wasPressedThisFrame)
        {
            SpawnAtFixedDistance();
        }

        if (mouse.rightButton.wasPressedThisFrame)
        {
            SpawnAtRaycastHit();
        }
    }

    private Vector3 CrosshairScreenPoint()
    {
        return new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);
    }

    private void SpawnAtFixedDistance()
    {
        if (fixedZPrefab == null)
        {
            Debug.LogWarning("ClickSpawner: no Fixed Z Prefab assigned.", this);
            return;
        }

        EraserRubber rubber = EraserRubber.Player;
        if (rubber != null && !rubber.TrySpend(crumbRubberCost, "Crumb Shot"))
        {
            HUD.Instance?.Toast("Not enough Rubber to spare for a Crumb Shot.");
            return;
        }

        Vector3 screenPoint = CrosshairScreenPoint();
        screenPoint.z = fixedZDistance;
        Vector3 spawnPosition = cam.ScreenToWorldPoint(screenPoint);

        // Feature 9 "Crumb Spread" upgrade fans out extra crumbs; one shot still costs 1 Rubber.
        for (int i = 0; i < CrumbsPerShot; i++)
        {
            float t = CrumbsPerShot == 1 ? 0f : i / (CrumbsPerShot - 1f) - 0.5f;
            Quaternion fan = Quaternion.AngleAxis(t * 2f * spreadDegrees, transform.up);
            Vector3 position = spawnPosition + transform.right * (t * 1.2f);
            GameObject spawned = Instantiate(fixedZPrefab, position, transform.rotation);
            if (spawned.TryGetComponent(out Rigidbody spawnedBody))
            {
                spawnedBody.linearVelocity = fan * transform.forward * launchSpeed;
            }
            Destroy(spawned, fixedZLifetime);
        }
    }

    /// <summary>Crumbs fired per left click (Feature 9 Crumb Spread upgrade sets 3).</summary>
    public int CrumbsPerShot { get; set; } = 1;

    private void SpawnAtRaycastHit()
    {
        if (raycastPrefab == null)
        {
            Debug.LogWarning("ClickSpawner: no Raycast Prefab assigned.", this);
            return;
        }

        Ray ray = cam.ScreenPointToRay(CrosshairScreenPoint());
        int queryMask = spawnLayers.value | blockingLayers.value;
        if (!Physics.Raycast(ray, out RaycastHit hit, maxRayDistance, queryMask, QueryTriggerInteraction.Ignore))
        {
            return;
        }

        bool onSpawnLayer = (spawnLayers.value & (1 << hit.collider.gameObject.layer)) != 0;
        if (!onSpawnLayer)
        {
            Debug.Log($"ClickSpawner: '{hit.collider.name}' is on layer " +
                      $"'{LayerMask.LayerToName(hit.collider.gameObject.layer)}', which is not in Spawn Layers. Nothing spawned.");
            return;
        }

        // Feature 6: each Tape Trap uses one roll from the inventory.
        if (PlayerInventory.Instance != null && !PlayerInventory.Instance.TryUseTape())
        {
            HUD.Instance?.Toast("Out of Tape Traps. Stapleton sells more.");
            return;
        }

        // Stand the object up along the surface normal ("tilted to the slope") with a random twist.
        Quaternion rotation = Quaternion.FromToRotation(Vector3.up, hit.normal) *
                              Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        Vector3 position = hit.point - hit.normal * sinkDepth;
        GameObject spawned = Instantiate(raycastPrefab, position, rotation);

        raycastSpawns.Enqueue(spawned);
        while (maxRaycastSpawns > 0 && raycastSpawns.Count > maxRaycastSpawns)
        {
            GameObject oldest = raycastSpawns.Dequeue();
            if (oldest != null)
            {
                Destroy(oldest);
            }
        }
    }
}
