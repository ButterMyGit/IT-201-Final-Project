using UnityEngine;

/// <summary>
/// Feature 14: a pushpin the pencils used to pin an eraser to the desk. Ram it (or press E next
/// to it) to knock it out and free the eraser underneath.
/// </summary>
public class PushPin : Interactable, IRammable
{
    [SerializeField] private AllyEraser pinned;
    [SerializeField] private float popDamage = 10f;
    [SerializeField] private Transform pinVisual;

    private bool popped;

    public Transform RamTarget => pinVisual != null ? pinVisual : transform;
    public override string Prompt => $"Free {(pinned != null ? pinned.AllyName : "the eraser")}. It will fight pencils and erase scribbles for you.";
    public override bool CanInteract => !popped;

    public bool TakeRam(float damage, HitZone zone, Vector3 hitPoint, Vector3 hitDirection, GameObject source)
    {
        if (popped || damage < popDamage)
        {
            return false;
        }
        Pop(hitDirection);
        return true;
    }

    public override void Interact()
    {
        Pop(Vector3.up);
    }

    private void Pop(Vector3 direction)
    {
        if (popped)
        {
            return;
        }
        popped = true;
        if (pinVisual != null)
        {
            pinVisual.SetParent(null, true);
            var rb = pinVisual.gameObject.AddComponent<Rigidbody>();
            pinVisual.gameObject.AddComponent<SphereCollider>().radius = 0.3f;
            rb.AddForce((direction.normalized + Vector3.up * 2f) * 6f, ForceMode.VelocityChange);
            rb.AddTorque(Random.insideUnitSphere * 10f, ForceMode.VelocityChange);
            Destroy(pinVisual.gameObject, 6f);
        }
        foreach (Collider c in GetComponents<Collider>())
        {
            c.enabled = false;
        }
        if (pinned != null)
        {
            pinned.Free();
        }
    }
}
