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

    private Rigidbody body;
    private TumbleDash dash;

    /// <summary>Damage multiplier from upgrades or the shop.</summary>
    public float DamageMultiplier { get; set; } = 1f;
    public float LastDamage { get; private set; }
    public HitZone LastZone { get; private set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        dash = GetComponent<TumbleDash>();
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

    /// <summary>Feature 4 decides where the hit landed. Feature 2 alone treats every hit the same.</summary>
    protected virtual HitZone ClassifyHit(IRammable target, Vector3 contactPoint) => HitZone.Body;

    protected virtual float ZoneMultiplier(HitZone zone) => 1f;

    /// <summary>Feature 6: downhill rams hit harder.</summary>
    protected virtual float SlopeMultiplier() => 1f;

    protected virtual void OnRamLanded(IRammable target, HitZone zone, float damage)
    {
    }
}
