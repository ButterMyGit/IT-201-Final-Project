using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A graphite scribble on the desk (Feature 12). It counts toward its zone's Scribble Meter until
/// the eraser erases it by dashing or braking over it (0.5 Rubber each, charges the Grinder).
/// Feature 3 makes the graphite slick: an eraser rolling over it loses its grip.
/// </summary>
[RequireComponent(typeof(Collider))]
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
        GetComponent<Collider>().isTrigger = true;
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

    private void OnTriggerStay(Collider other)
    {
        if (erased)
        {
            return;
        }
        EraserRubber rubber = other.GetComponentInParent<EraserRubber>();
        if (rubber == null || rubber != EraserRubber.Player)
        {
            return;
        }
        var controller = rubber.GetComponent<EraserPlayerController>();
        var dash = rubber.GetComponent<TumbleDash>();
        bool scrubbing = (dash != null && dash.IsDashing) || (controller != null && controller.IsBraking);
        if (scrubbing)
        {
            Erase(rubber);
        }
        else
        {
            // Feature 3: graphite is slick; rolling over it without scrubbing makes the eraser slide.
            rubber.GetComponent<SurfaceResponse>()?.Report(SurfaceKind.Graphite);
        }
    }

    private void Erase(EraserRubber rubber)
    {
        erased = true;
        rubber.Drain(eraseCost, "erasing");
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
