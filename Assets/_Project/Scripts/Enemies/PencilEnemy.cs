using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A hovering No. 2 pencil. Its length is its health. Feature 2: a ram of at least the snap
/// threshold first snaps the tip (no more stabbing), then a second one snaps the whole pencil
/// into two halves and drops its pink cap eraser (+15 Rubber). Smaller hits wear length off.
/// </summary>
public class PencilEnemy : MonoBehaviour, IRammable
{
    public enum Kind
    {
        Jabber,
        Stabber,
        Colored,
        Captain,
        GeneralClick,
    }

    public static readonly List<PencilEnemy> All = new List<PencilEnemy>();
    public static event Action<PencilEnemy> AnySnapped;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        All.Clear();
        AnySnapped = null;
    }

    [SerializeField] private Kind kind = Kind.Jabber;
    [SerializeField] private float maxLength = 100f;
    [Tooltip("Damage in a single ram that snaps the tip, then the whole pencil.")]
    [SerializeField] private float snapThreshold = 40f;
    [Tooltip("Visual child that hovers and gets shorter as length is lost (tip points along +Z).")]
    [SerializeField] private Transform body;
    [Tooltip("The sharpened graphite tip piece; hidden when the tip snaps.")]
    [SerializeField] private GameObject tipPiece;
    [SerializeField] private Transform tipPoint;
    [SerializeField] private GameObject brokenPrefab;
    [SerializeField] private GameObject tipDebrisPrefab;
    [SerializeField] private RubberPickup capEraserPrefab;
    [SerializeField] private float minVisualLength = 0.35f;
    [SerializeField] private float hitCooldown = 0.25f;

    private Vector3 bodyBaseScale;
    private float lastHitTime = -10f;

    public Kind EnemyKind => kind;
    public float Length { get; protected set; }
    public float MaxLength => maxLength;
    public bool TipSnapped { get; protected set; }
    public bool IsDead { get; private set; }
    public bool CanStab => !TipSnapped && !IsDead;
    public Transform Body => body;
    public Vector3 TipPosition => tipPoint != null ? tipPoint.position : body.position + body.forward * 3.5f;
    public Vector3 TipDirection => body.forward;
    public Transform RamTarget => body != null ? body : transform;
    public float SnapThreshold => snapThreshold;
    /// <summary>True while stuck in a tape trap or grabbed by the Grinder.</summary>
    public bool IsDisabled => Time.time < disabledUntil;

    private float disabledUntil;

    public event Action<PencilEnemy> TipSnappedEvent;
    public event Action<PencilEnemy> Snapped;

    protected virtual void Awake()
    {
        Length = maxLength;
        if (body != null)
        {
            bodyBaseScale = body.localScale;
        }
    }

    protected virtual void OnEnable() => All.Add(this);

    protected virtual void OnDisable() => All.Remove(this);

    public void Configure(float length, float threshold)
    {
        maxLength = length;
        Length = length;
        snapThreshold = threshold;
        UpdateVisual();
    }

    public void Disable(float seconds)
    {
        disabledUntil = Mathf.Max(disabledUntil, Time.time + seconds);
    }

    public virtual bool TakeRam(float damage, HitZone zone, Vector3 hitPoint, Vector3 hitDirection, GameObject source)
    {
        if (IsDead || Time.time - lastHitTime < hitCooldown)
        {
            return false;
        }
        lastHitTime = Time.time;

        if (damage >= snapThreshold)
        {
            if (!TipSnapped)
            {
                SnapTip(damage);
            }
            else
            {
                FullSnap(hitDirection);
            }
            return true;
        }

        LoseLength(damage, hitDirection);
        return true;
    }

    /// <summary>Wears length off (damage, scribbling, grinding). Snaps the pencil at zero.</summary>
    public void LoseLength(float amount, Vector3 direction = default)
    {
        if (IsDead)
        {
            return;
        }
        Length = Mathf.Max(0f, Length - amount);
        UpdateVisual();
        if (Length <= 0f)
        {
            FullSnap(direction);
        }
    }

    protected virtual void SnapTip(float damage)
    {
        TipSnapped = true;
        if (tipPiece != null)
        {
            tipPiece.SetActive(false);
        }
        if (tipDebrisPrefab != null)
        {
            GameObject debris = Instantiate(tipDebrisPrefab, TipPosition, body.rotation);
            if (debris.TryGetComponent(out Rigidbody rb))
            {
                rb.AddForce((Vector3.up + UnityEngine.Random.insideUnitSphere) * 4f, ForceMode.VelocityChange);
            }
            Destroy(debris, 8f);
        }
        Length = Mathf.Max(1f, Length - damage * 0.25f);
        UpdateVisual();
        HUD.Instance?.Toast($"{DisplayName} lost its point. Figuratively, too.");
        TipSnappedEvent?.Invoke(this);
    }

    /// <summary>Restore the tip (General Click regenerates lead).</summary>
    protected void RestoreTip()
    {
        TipSnapped = false;
        if (tipPiece != null)
        {
            tipPiece.SetActive(true);
        }
    }

    protected virtual void FullSnap(Vector3 hitDirection)
    {
        if (IsDead)
        {
            return;
        }
        IsDead = true;

        if (brokenPrefab != null)
        {
            GameObject broken = Instantiate(brokenPrefab, body.position, body.rotation);
            broken.transform.localScale = Vector3.Scale(broken.transform.localScale, new Vector3(1f, 1f, body.localScale.z / Mathf.Max(0.01f, bodyBaseScale.z)));
            foreach (Rigidbody half in broken.GetComponentsInChildren<Rigidbody>())
            {
                Vector3 away = (half.position - body.position).normalized;
                half.AddForce((away * 3f + Vector3.up * 3f + hitDirection * 2f), ForceMode.VelocityChange);
                half.AddTorque(UnityEngine.Random.insideUnitSphere * 6f, ForceMode.VelocityChange);
            }
        }
        if (capEraserPrefab != null)
        {
            RubberPickup cap = Instantiate(capEraserPrefab, body.position, Quaternion.identity);
            if (Physics.Raycast(body.position + Vector3.up, Vector3.down, out RaycastHit hit, 30f, LayerMask.GetMask("Ground")))
            {
                cap.SetBasePosition(hit.point + Vector3.up * 0.6f);
            }
        }

        HUD.Instance?.Toast($"{DisplayName} snapped. It had it coming.");
        Snapped?.Invoke(this);
        AnySnapped?.Invoke(this);
        Destroy(gameObject);
    }

    public virtual string DisplayName => kind switch
    {
        Kind.Jabber => "Jabber",
        Kind.Stabber => "Stabber",
        Kind.Colored => "Colored Pencil",
        Kind.Captain => "Captain",
        Kind.GeneralClick => "General Click",
        _ => "Pencil",
    };

    protected void UpdateVisual()
    {
        if (body == null)
        {
            return;
        }
        float fraction = Mathf.Lerp(minVisualLength, 1f, Mathf.Clamp01(Length / Mathf.Max(1f, maxLength)));
        body.localScale = new Vector3(bodyBaseScale.x, bodyBaseScale.y, bodyBaseScale.z * fraction);
    }
}
