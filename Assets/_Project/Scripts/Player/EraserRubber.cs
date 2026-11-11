using System;
using UnityEngine;

/// <summary>
/// Feature 10 (Economy, core): Rubber is the eraser's health, size and ammo in one number.
/// It is drained by hits, braking, shots, sandpaper and erasing, and refilled by pencil cap
/// erasers and Supply Drawer rubber bits. Rubber drives the eraser's localScale and mass.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class EraserRubber : MonoBehaviour
{
    public static EraserRubber Player { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Player = null;
    }

    [SerializeField] private float maxRubber = 100f;
    [SerializeField] private float startRubber = 100f;
    [Tooltip("Scale at zero Rubber, as a fraction of full size.")]
    [SerializeField] private float minScale = 0.4f;
    [SerializeField] private float baseMass = 1f;
    [Tooltip("Seconds of invulnerability after a hit (continuous drains ignore this).")]
    [SerializeField] private float hitInvulnerability = 0.35f;

    private Rigidbody body;
    private Vector3 baseScale;
    private float invulnerableUntil;
    private bool depleted;

    public float Current { get; private set; }
    public float Max => maxRubber;
    public float Fraction => maxRubber <= 0f ? 0f : Current / maxRubber;
    public float ScaleFactor => Mathf.Lerp(minScale, 1f, Fraction);
    /// <summary>Total Rubber lost since the last ResetLossCounter (used by the report card).</summary>
    public float LossCounter { get; private set; }

    /// <summary>(current, delta, reason)</summary>
    public event Action<float, float, string> Changed;
    public event Action Depleted;

    private void Awake()
    {
        Player = this;
        body = GetComponent<Rigidbody>();
        baseScale = transform.localScale;
        Current = Mathf.Clamp(startRubber, 0f, maxRubber);
        ApplySize();
    }

    /// <summary>Spends Rubber only if there is enough (shots, purchases).</summary>
    public bool TrySpend(float amount, string reason)
    {
        if (Current - amount < 1f)
        {
            return false;
        }
        Change(-amount, reason);
        return true;
    }

    /// <summary>A hit from an enemy. Respects the short invulnerability window.</summary>
    public void Hit(float amount, string reason)
    {
        if (Time.time < invulnerableUntil)
        {
            return;
        }
        invulnerableUntil = Time.time + hitInvulnerability;
        Change(-amount, reason);
    }

    /// <summary>Continuous or cost drain (brake, sandpaper, erasing, impaled).</summary>
    public void Drain(float amount, string reason) => Change(-amount, reason);

    public void Refill(float amount, string reason) => Change(amount, reason);

    public void ResetLossCounter() => LossCounter = 0f;

    private void Change(float delta, string reason)
    {
        if (depleted || Mathf.Approximately(delta, 0f))
        {
            return;
        }
        float before = Current;
        Current = Mathf.Clamp(Current + delta, 0f, maxRubber);
        float applied = Current - before;
        if (applied < 0f)
        {
            LossCounter -= applied;
        }
        ApplySize();
        Changed?.Invoke(Current, applied, reason);

        if (Current <= 0f)
        {
            depleted = true;
            Depleted?.Invoke();
        }
    }

    private void ApplySize()
    {
        float s = ScaleFactor;
        transform.localScale = baseScale * s;
        body.mass = baseMass * s * s;
    }
}
