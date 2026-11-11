using UnityEngine;

/// <summary>Crumb Shot projectile: damages the first rammable thing it hits.</summary>
[RequireComponent(typeof(Rigidbody))]
public class Crumb : MonoBehaviour
{
    [SerializeField] private float damage = 8f;

    private bool spent;

    public static float DamageMultiplier { get; set; } = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        DamageMultiplier = 1f;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (spent)
        {
            return;
        }
        IRammable target = collision.collider.GetComponentInParent<IRammable>();
        if (target == null)
        {
            return;
        }
        spent = true;
        Vector3 direction = GetComponent<Rigidbody>().linearVelocity.normalized;
        target.TakeRam(damage * DamageMultiplier, HitZone.Projectile, collision.GetContact(0).point, direction, gameObject);
        Destroy(gameObject, 0.1f);
    }
}
