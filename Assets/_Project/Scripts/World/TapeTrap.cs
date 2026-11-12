using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Feature 6: a sticky strip of tape placed with right click (raycast + LayerMask). Pencils that
/// hover over it get stuck for a few seconds. Best laid at chokepoints like the ruler bridges.
/// </summary>
[RequireComponent(typeof(Collider))]
public class TapeTrap : MonoBehaviour
{
    [SerializeField] private float snareSeconds = 4.5f;
    [SerializeField] private int maxSnares = 2;
    [SerializeField] private float lifetime = 60f;
    [SerializeField] private Transform visual;

    private readonly HashSet<PencilEnemy> snared = new HashSet<PencilEnemy>();

    private void Start()
    {
        GetComponent<Collider>().isTrigger = true;
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter(Collider other)
    {
        PencilEnemy pencil = other.GetComponentInParent<PencilEnemy>();
        if (pencil == null || pencil.IsDead || snared.Contains(pencil))
        {
            return;
        }
        snared.Add(pencil);
        pencil.Disable(snareSeconds);
        HUD.Instance?.Toast($"{pencil.DisplayName} is stuck in your tape! Hit it from the side!", 1.5f);
        if (visual != null)
        {
            visual.localScale = Vector3.Scale(visual.localScale, new Vector3(0.9f, 1f, 0.9f));
        }
        if (snared.Count >= maxSnares)
        {
            Destroy(gameObject, snareSeconds);
        }
    }
}
