using UnityEngine;

/// <summary>A trigger area of special desk surface (graphite slick, glue puddle, sandpaper strip).</summary>
[RequireComponent(typeof(Collider))]
public class SurfaceZone : MonoBehaviour
{
    [SerializeField] private SurfaceKind kind = SurfaceKind.Glue;

    public SurfaceKind Kind => kind;

    private void Start()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerStay(Collider other)
    {
        SurfaceResponse response = other.GetComponentInParent<SurfaceResponse>();
        if (response != null)
        {
            response.Report(kind);
        }
        if (kind == SurfaceKind.Glue)
        {
            // Glue bogs down any eraser, rescued allies included.
            AllyEraser ally = other.GetComponentInParent<AllyEraser>();
            if (ally != null)
            {
                ally.Bog(0.4f);
            }
        }
    }
}
