using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// A ruler standing upright at a zone gate. When the zone is cleared it swings down across the
/// trench and becomes the bridge to the next zone.
/// </summary>
public class RulerBridge : MonoBehaviour
{
    [Tooltip("Hinge rotation (local euler X) when raised and when lowered.")]
    [SerializeField] private float raisedAngle = -90f;
    [SerializeField] private float loweredAngle = 0f;
    [SerializeField] private float lowerSeconds = 2.5f;
    [Tooltip("Blocks NavMesh paths across the trench while the ruler is raised.")]
    [SerializeField] private NavMeshObstacle blocker;

    private float progress = -1f;

    public bool IsLowered { get; private set; }

    private void Awake()
    {
        SetAngle(raisedAngle);
        if (blocker != null)
        {
            blocker.enabled = true;
        }
    }

    public void Lower()
    {
        if (IsLowered || progress >= 0f)
        {
            return;
        }
        progress = 0f;
    }

    private void Update()
    {
        if (progress < 0f || IsLowered)
        {
            return;
        }
        progress += Time.deltaTime / lowerSeconds;
        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress));
        // A little bounce at the end, like a dropped ruler.
        float bounce = progress > 0.85f ? Mathf.Sin((progress - 0.85f) / 0.15f * Mathf.PI) * 4f : 0f;
        SetAngle(Mathf.Lerp(raisedAngle, loweredAngle, t) - bounce);
        if (progress >= 1f)
        {
            SetAngle(loweredAngle);
            IsLowered = true;
            if (blocker != null)
            {
                blocker.enabled = false;
            }
        }
    }

    private void SetAngle(float angle)
    {
        transform.localRotation = Quaternion.Euler(angle, transform.localEulerAngles.y, 0f);
    }
}
