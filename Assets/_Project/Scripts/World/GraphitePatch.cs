using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A graphite scribble on the desk (Feature 12). It counts toward its zone's Scribble Meter until
/// the eraser erases it by dashing or braking over it (0.5 Rubber each, charges the Grinder).
/// Feature 3 makes the graphite slick: an eraser rolling over it loses its grip.
/// </summary>
public class GraphitePatch : MonoBehaviour
{
    public static readonly List<GraphitePatch> All = new List<GraphitePatch>();
    public static event Action<GraphitePatch> Erased;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        All.Clear();
        Erased = null;
    }

    [SerializeField] private float eraseCost = 0.5f;
    [SerializeField] private Renderer visual;

    private Zone zone;
    private bool erased;

    public Zone Zone => zone;

    private void OnEnable() => All.Add(this);

    private void OnDisable() => All.Remove(this);

    private void Start()
    {
        zone = Zone.All.Find(z => z.Contains(transform.position));
        if (zone != null)
        {
            zone.ScribbleCount++;
        }
    }

    public void SetColor(Color color)
    {
        if (visual != null)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            visual.SetPropertyBlock(block);
        }
    }

    /// <summary>True when a point (an eraser's center) is over the drawn scribble.</summary>
    public bool IsUnder(Vector3 point, float margin = 0f)
    {
        return !erased && SurfaceZone.FootprintContains(visual != null ? visual.transform : transform, true, point, margin);
    }

    /// <summary>Feature 3: graphite is slick wherever a scribble is drawn.</summary>
    public static bool AnyUnder(Vector3 point)
    {
        foreach (GraphitePatch patch in All)
        {
            if (patch.IsUnder(point))
            {
                return true;
            }
        }
        return false;
    }

    private void Update()
    {
        EraserRubber rubber = EraserRubber.Player;
        if (erased || rubber == null)
        {
            return;
        }
        // Erasing needs the eraser's center over the scribble while dashing or braking,
        // so the nose brushing the edge of a scribble does nothing.
        if (!rubber.TryGetComponent(out SurfaceResponse surface) || !IsUnder(surface.Center, 0.3f))
        {
            return;
        }
        bool dashing = rubber.TryGetComponent(out TumbleDash dash) && dash.IsDashing;
        bool braking = rubber.TryGetComponent(out EraserPlayerController controller) && controller.IsBraking;
        if (dashing || braking)
        {
            Erase(rubber);
        }
    }

    /// <summary>Erased by a rescued ally: no Rubber cost to the player.</summary>
    public void EraseByAlly()
    {
        Erase(null);
    }

    private void Erase(EraserRubber rubber)
    {
        erased = true;
        rubber?.Drain(eraseCost, "erasing");
        if (zone != null)
        {
            zone.ScribbleCount = Mathf.Max(0, zone.ScribbleCount - 1);
        }
        Erased?.Invoke(this);
        Destroy(gameObject);
    }

    /// <summary>Removes the patch without the eraser (used when a zone resets or for tests).</summary>
    public void Remove()
    {
        if (erased)
        {
            return;
        }
        erased = true;
        if (zone != null)
        {
            zone.ScribbleCount = Mathf.Max(0, zone.ScribbleCount - 1);
        }
        Destroy(gameObject);
    }

    public static GraphitePatch NearestTo(Vector3 position, float maxDistance)
    {
        GraphitePatch best = null;
        float bestSqr = maxDistance * maxDistance;
        foreach (GraphitePatch patch in All)
        {
            float sqr = (patch.transform.position - position).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                best = patch;
            }
        }
        return best;
    }
}
