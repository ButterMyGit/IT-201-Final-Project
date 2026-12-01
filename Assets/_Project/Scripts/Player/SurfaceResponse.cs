using UnityEngine;

/// <summary>Surface types that change how the eraser grips the desk.</summary>
public enum SurfaceKind
{
    Normal,
    Graphite,
    Glue,
    Sandpaper,
}

/// <summary>
/// Feature 3 (Physics, additional): graphite slicks and glue puddles, opposite surface physics.
/// Graphite swaps the eraser onto a zero-friction material and kills its grip, so it slides;
/// glue swaps it onto a sticky material, caps its speed and adds heavy drag, so it bogs down.
/// Each physics step it checks the surface under the eraser's center and applies the strongest one.
/// </summary>
[RequireComponent(typeof(EraserPlayerController))]
public class SurfaceResponse : MonoBehaviour
{
    [SerializeField] private PhysicsMaterial normalMaterial;
    [SerializeField] private PhysicsMaterial slickMaterial;
    [SerializeField] private PhysicsMaterial glueMaterial;

    [Header("Graphite")]
    [SerializeField] private float slickGrip = 0.12f;

    [Header("Glue")]
    [SerializeField] private float glueSpeed = 0.35f;
    [SerializeField] private float glueDrag = 4f;

    [Header("Sandpaper (Feature 6)")]
    [SerializeField] private float sandpaperSpeed = 1.35f;
    [SerializeField] private float sandpaperRubberPerSecond = 3f;

    private EraserPlayerController controller;
    private Collider bodyCollider;
    private Rigidbody body;
    private EraserRubber rubber;

    public SurfaceKind Current { get; private set; } = SurfaceKind.Normal;

    private void Awake()
    {
        controller = GetComponent<EraserPlayerController>();
        bodyCollider = GetComponent<Collider>();
        body = GetComponent<Rigidbody>();
        rubber = GetComponent<EraserRubber>();
    }

    /// <summary>The eraser's center, the point that decides which surface it is on.</summary>
    public Vector3 Center => bodyCollider != null ? bodyCollider.bounds.center : transform.position;

    private void FixedUpdate()
    {
        // Only the surface directly under the eraser's center counts, so brushing the edge of a
        // puddle does nothing. Glue wins over graphite (it's stickier), then sandpaper.
        SurfaceKind next = SurfaceZone.At(Center);

        if (next != Current)
        {
            Current = next;
            switch (Current)
            {
                case SurfaceKind.Graphite:
                    HUD.Instance?.Toast("Slick graphite! No grip...", 1.2f);
                    break;
                case SurfaceKind.Glue:
                    HUD.Instance?.Toast("Glue! You're bogged down.", 1.2f);
                    break;
                case SurfaceKind.Sandpaper:
                    HUD.Instance?.Toast("Sandpaper shortcut: fast, but it grinds your Rubber!", 1.5f);
                    break;
            }
        }

        switch (Current)
        {
            case SurfaceKind.Graphite:
                Apply(slickMaterial, slickGrip, 1f, 0f);
                break;
            case SurfaceKind.Glue:
                Apply(glueMaterial, 1f, glueSpeed, glueDrag);
                break;
            case SurfaceKind.Sandpaper:
                Apply(normalMaterial, 1.3f, sandpaperSpeed, 0f);
                if (body.linearVelocity.sqrMagnitude > 1f)
                {
                    rubber?.Drain(sandpaperRubberPerSecond * Time.fixedDeltaTime, "sandpaper");
                }
                break;
            default:
                Apply(normalMaterial, 1f, 1f, 0f);
                break;
        }
    }

    private void Apply(PhysicsMaterial material, float grip, float speed, float drag)
    {
        if (material != null && bodyCollider.sharedMaterial != material)
        {
            bodyCollider.sharedMaterial = material;
        }
        controller.GripMultiplier = grip;
        controller.SpeedMultiplier = speed;
        body.linearDamping = drag;
    }
}
