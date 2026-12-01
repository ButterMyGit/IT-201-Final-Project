using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A patch of special desk surface (graphite slick, glue puddle, sandpaper strip). It has no
/// trigger: erasers ask <see cref="At"/> whether the point under their center lies inside the
/// patch's drawn footprint, so a surface only applies once you are actually on it.
/// </summary>
public class SurfaceZone : MonoBehaviour
{
    public static readonly List<SurfaceZone> All = new List<SurfaceZone>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        All.Clear();
    }

    [SerializeField] private SurfaceKind kind = SurfaceKind.Glue;
    [Tooltip("The visual whose unit shape (cylinder or cube primitive) is the footprint.")]
    [SerializeField] private Transform footprint;
    [Tooltip("True for a cylinder (ellipse footprint), false for a cube (rectangle footprint).")]
    [SerializeField] private bool round = true;

    public SurfaceKind Kind => kind;

    private void OnEnable() => All.Add(this);

    private void OnDisable() => All.Remove(this);

    /// <summary>True when a world point (an eraser's center) sits over this patch.</summary>
    public bool Contains(Vector3 point) => FootprintContains(footprint != null ? footprint : transform, round, point, 0f);

    /// <summary>
    /// Shared footprint test: the point is projected into the visual's local space, where a unit
    /// cylinder or cube primitive spans -0.5..0.5 on X and Z. Margin is in world units.
    /// </summary>
    public static bool FootprintContains(Transform shape, bool round, Vector3 point, float margin)
    {
        Vector3 local = shape.InverseTransformPoint(point);
        // Ignore anything well above or below the patch (bridges, other levels).
        if (Mathf.Abs(point.y - shape.position.y) > 2.5f)
        {
            return false;
        }
        Vector3 scale = shape.lossyScale;
        float hx = 0.5f + margin / Mathf.Max(0.01f, Mathf.Abs(scale.x));
        float hz = 0.5f + margin / Mathf.Max(0.01f, Mathf.Abs(scale.z));
        if (round)
        {
            float nx = local.x / hx;
            float nz = local.z / hz;
            return nx * nx + nz * nz <= 1f;
        }
        return Mathf.Abs(local.x) <= hx && Mathf.Abs(local.z) <= hz;
    }

    /// <summary>The strongest surface under a point: glue, then graphite, then sandpaper.</summary>
    public static SurfaceKind At(Vector3 point)
    {
        SurfaceKind best = SurfaceKind.Normal;
        foreach (SurfaceZone zone in All)
        {
            if (Rank(zone.kind) > Rank(best) && zone.Contains(point))
            {
                best = zone.kind;
            }
        }
        if (Rank(SurfaceKind.Graphite) > Rank(best) && GraphitePatch.AnyUnder(point))
        {
            best = SurfaceKind.Graphite;
        }
        return best;
    }

    private static int Rank(SurfaceKind kind) => kind switch
    {
        SurfaceKind.Glue => 3,
        SurfaceKind.Graphite => 2,
        SurfaceKind.Sandpaper => 1,
        _ => 0,
    };
}
