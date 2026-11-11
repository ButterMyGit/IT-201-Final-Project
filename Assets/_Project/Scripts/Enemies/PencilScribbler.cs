using UnityEngine;

/// <summary>
/// Feature 12 (Economy, additional): pencils spend their own length to scribble graphite patches
/// across the desk. The fuller their zone's Scribble Meter, the faster they scribble and move
/// (positive feedback for the pencils), but every scribble makes them shorter.
/// </summary>
[RequireComponent(typeof(PencilEnemy))]
public class PencilScribbler : MonoBehaviour
{
    [SerializeField] private GraphitePatch patchPrefab;
    [SerializeField] private float baseInterval = 7f;
    [SerializeField] private float lengthCost = 3f;
    [SerializeField] private Color scribbleColor = new Color(0.15f, 0.15f, 0.17f);
    [Tooltip("Never scribble while the pencil is shorter than this.")]
    [SerializeField] private float minLength = 15f;

    private PencilEnemy pencil;
    private JabberAI jabber;
    private float nextScribble;

    private void Awake()
    {
        pencil = GetComponent<PencilEnemy>();
        jabber = GetComponent<JabberAI>();
        nextScribble = Time.time + Random.Range(2f, baseInterval);
    }

    private void Update()
    {
        Zone zone = Zone.All.Find(z => z.Contains(transform.position));
        float fill = zone != null ? zone.ScribbleFill : 0f;
        if (jabber != null)
        {
            jabber.SpeedMultiplier = 1f + fill * 0.6f;
        }

        if (Time.time < nextScribble || pencil.IsDead || pencil.IsDisabled || patchPrefab == null)
        {
            return;
        }
        nextScribble = Time.time + baseInterval * Mathf.Lerp(1f, 0.35f, fill) * Random.Range(0.8f, 1.2f);

        if (pencil.Length < minLength || (jabber != null && jabber.IsAttacking) || zone == null || !zone.IsActive)
        {
            return;
        }

        Vector3 origin = transform.position + Random.insideUnitSphere * 2f;
        origin.y = transform.position.y + 5f;
        if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 15f, LayerMask.GetMask("Ground"), QueryTriggerInteraction.Ignore))
        {
            return;
        }
        if (GraphitePatch.NearestTo(hit.point, 1.8f) != null)
        {
            return;
        }

        GraphitePatch patch = Instantiate(patchPrefab, hit.point + hit.normal * 0.02f,
            Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        patch.SetColor(scribbleColor);
        pencil.LoseLength(lengthCost);
    }
}
