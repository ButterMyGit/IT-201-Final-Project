using UnityEngine;

/// <summary>One of the Highlighter Twins. Ramming them costs trust (Feature 15).</summary>
public class Highlighter : MonoBehaviour, IRammable
{
    [SerializeField] private HighlighterCamp camp;
    [SerializeField] private float cooldown = 1f;

    private float lastHit = -10f;

    public Transform RamTarget => transform;

    public bool TakeRam(float damage, HitZone zone, Vector3 hitPoint, Vector3 hitDirection, GameObject source)
    {
        if (Time.time - lastHit < cooldown || camp == null)
        {
            return false;
        }
        // Only the player's own rams and crumbs upset them, not allies.
        if (source != null && source.GetComponentInParent<AllyEraser>() != null)
        {
            return false;
        }
        lastHit = Time.time;
        camp.OnRammed();
        return true;
    }
}
