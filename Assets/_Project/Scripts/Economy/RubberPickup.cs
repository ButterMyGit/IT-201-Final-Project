using System;
using UnityEngine;

/// <summary>
/// A pickup that refills Rubber: pink pencil cap erasers dropped by snapped pencils (+15)
/// and rubber bits from Supply Drawers (+10). Spins and bobs; collected on touch.
/// </summary>
[RequireComponent(typeof(Collider))]
public class RubberPickup : MonoBehaviour
{
    [SerializeField] private float amount = 15f;
    [SerializeField] private string label = "Cap eraser";
    [SerializeField] private float spinSpeed = 120f;
    [SerializeField] private float bobHeight = 0.2f;
    [SerializeField] private float lifetime = 0f;

    public event Action<RubberPickup> Collected;

    private Vector3 basePosition;
    private float phase;

    public float Amount
    {
        get => amount;
        set => amount = value;
    }

    private void Start()
    {
        GetComponent<Collider>().isTrigger = true;
        basePosition = transform.position;
        phase = UnityEngine.Random.value * 10f;
        if (lifetime > 0f)
        {
            Destroy(gameObject, lifetime);
        }
    }

    private void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        transform.position = basePosition + Vector3.up * (Mathf.Sin((Time.time + phase) * 3f) * bobHeight);
    }

    private void OnTriggerEnter(Collider other)
    {
        EraserRubber rubber = other.GetComponentInParent<EraserRubber>();
        if (rubber == null || rubber != EraserRubber.Player)
        {
            return;
        }
        rubber.Refill(amount, label);
        HUD.Instance?.Toast($"+{amount:0} Rubber ({label})");
        Collected?.Invoke(this);
        Destroy(gameObject);
    }

    /// <summary>Re-anchor the bob after the pickup is moved (e.g. dropped onto the ground).</summary>
    public void SetBasePosition(Vector3 position)
    {
        transform.position = position;
        basePosition = position;
    }
}
