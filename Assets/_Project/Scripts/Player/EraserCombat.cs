using UnityEngine;

/// <summary>
/// Turns the eraser's collisions into ram damage: damage = impact speed × mass × scale.
/// Feature 2 (ram damage), Feature 4 (side vs point) and Feature 6 (downhill rams) live here.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class EraserCombat : MonoBehaviour
{
    [Tooltip("Damage per (unit/s of impact speed × kg of mass).")]
    [SerializeField] private float damagePerImpact = 4f;
    [Tooltip("Extra damage while Tumble Dashing.")]
    [SerializeField] private float dashMultiplier = 1.6f;
    [Tooltip("Impacts slower than this do nothing.")]
    [SerializeField] private float minImpactSpeed = 3f;

    [Header("Feature 6: downhill rams")]
    [Tooltip("Downhill speed x steepness that gives the full bonus (10 units/s down a 30 degree slope is about 13).")]
    [SerializeField] private float downhillSpeedForMax = 10f;
    [SerializeField] private float downhillMaxMultiplier = 2f;

    [Header("Feature 4: side vs point")]
    [Tooltip("Contacts beyond this fraction of the half-length toward the tip count as the point.")]
    [SerializeField] private float tipZone = 0.55f;
    [Tooltip("Approaches whose |dot| with the pencil axis is below this count as side hits.")]
    [SerializeField] private float sideAlignment = 0.5f;
    [SerializeField] private float sideMultiplier = 2f;
    [SerializeField] private float tipMultiplier = 0.4f;
    [SerializeField] private float tipStabDamage = 10f;

    private Rigidbody body;
    private TumbleDash dash;
    private EraserRubber rubber;

    /// <summary>Damage multiplier from upgrades or the shop.</summary>
    public float DamageMultiplier { get; set; } = 1f;
    public float LastDamage { get; private set; }
    public HitZone LastZone { get; private set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        dash = GetComponent<TumbleDash>();
        rubber = GetComponent<EraserRubber>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        IRammable target = collision.collider.GetComponentInParent<IRammable>();
        if (target == null)
        {
            return;
        }

        ContactPoint contact = collision.GetContact(0);
        float impactSpeed = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, contact.normal));
        impactSpeed = Mathf.Max(impactSpeed, collision.relativeVelocity.magnitude * 0.6f);
        if (impactSpeed < minImpactSpeed)
        {
            return;
        }

        Vector3 hitDirection = body.linearVelocity.sqrMagnitude > 0.01f ? body.linearVelocity.normalized : -contact.normal;
        HitZone zone = ClassifyHit(target, contact.point);
        float damage = impactSpeed * body.mass * damagePerImpact * DamageMultiplier * (dash != null && dash.IsDashing ? dashMultiplier : 1f) * ZoneMultiplier(zone) * SlopeMultiplier();

        if (target.TakeRam(damage, zone, contact.point, hitDirection, gameObject))
        {
            LastDamage = damage;
            LastZone = zone;
            OnRamLanded(target, zone, damage);
        }
    }

    /// <summary>
    /// Feature 4 (Tactical, core): hit the side, not the point. A dot product between the pencil's
    /// tip axis and the contact point decides where the hit landed: the side takes 2x damage,
    /// ramming the sharpened tip stabs the eraser instead.
    /// </summary>
    private HitZone ClassifyHit(IRammable target, Vector3 contactPoint)
    {
        if (target is not PencilEnemy pencil || pencil.Body == null)
        {
            return HitZone.Body;
        }

        Vector3 axis = pencil.TipDirection;
        Vector3 toContact = contactPoint - pencil.Body.position;
        float halfLength = Mathf.Max(0.5f, Vector3.Distance(pencil.TipPosition, pencil.Body.position));
        float along = Vector3.Dot(toContact, axis) / halfLength; // -1 = back end, +1 = tip

        // How square-on the approach is: 0 = perpendicular to the pencil (a side hit).
        Vector3 approach = Vector3.ProjectOnPlane(-toContact, Vector3.up).normalized;
        float alignment = Mathf.Abs(Vector3.Dot(approach, Vector3.ProjectOnPlane(axis, Vector3.up).normalized));

        if (along > tipZone && pencil.CanStab)
        {
            return HitZone.Tip;
        }
        if (alignment < sideAlignment)
        {
            return HitZone.Side;
        }
        return HitZone.Body;
    }

    private float ZoneMultiplier(HitZone zone) => zone switch
    {
        HitZone.Side => sideMultiplier,
        HitZone.Tip => tipMultiplier,
        _ => 1f,
    };

    /// <summary>
    /// Feature 6 (Tactical, additional): downhill rams hit harder. The faster the eraser is
    /// coming down a slope, the bigger the bonus (up to 2x).
    /// </summary>
    private float SlopeMultiplier()
    {
        // Slope under the eraser and how fast it is travelling down that slope.
        if (!Physics.Raycast(body.worldCenterOfMass, Vector3.down, out RaycastHit ground, 3f, LayerMask.GetMask("Ground"),
                QueryTriggerInteraction.Ignore))
        {
            return 1f;
        }
        Vector3 downhill = Vector3.ProjectOnPlane(Vector3.down, ground.normal);
        if (downhill.sqrMagnitude < 0.0001f)
        {
            return 1f; // flat
        }
        float steepness = 1f - ground.normal.y; // 0 flat, ~0.13 at 30 degrees
        float descent = Mathf.Max(0f, Vector3.Dot(body.linearVelocity, downhill.normalized)) * steepness * 10f;
        float bonus = Mathf.Clamp01(descent / downhillSpeedForMax) * (downhillMaxMultiplier - 1f);
        if (bonus > 0.25f)
        {
            HUD.Instance?.Toast($"DOWNHILL RAM x{1f + bonus:0.0}!", 1f);
        }
        return 1f + bonus;
    }

    private void OnRamLanded(IRammable target, HitZone zone, float damage)
    {
        switch (zone)
        {
            case HitZone.Tip:
                // Rammed the point: the pencil stabs back and knocks the eraser away.
                rubber?.Hit(tipStabDamage, "rammed a pencil tip");
                Vector3 away = Vector3.ProjectOnPlane(body.position - target.RamTarget.position, Vector3.up).normalized;
                body.AddForce(away * 6f + Vector3.up * 2f, ForceMode.VelocityChange);
                HUD.Instance?.Toast("OUCH! You rammed the point. Hit pencils from the side!");
                break;
            case HitZone.Side:
                HUD.Instance?.Toast($"SIDE HIT x{sideMultiplier:0}! {damage:0} damage", 1.2f);
                break;
        }
    }
}
