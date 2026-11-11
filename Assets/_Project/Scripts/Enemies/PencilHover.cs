using UnityEngine;

/// <summary>Bobs and sways a pencil's body on a sine wave so it reads as hovering.</summary>
public class PencilHover : MonoBehaviour
{
    [SerializeField] private Transform body;
    [SerializeField] private float hoverHeight = 1.4f;
    [SerializeField] private float bobAmplitude = 0.25f;
    [SerializeField] private float bobSpeed = 2.2f;
    [SerializeField] private float swayDegrees = 6f;
    [SerializeField] private float swaySpeed = 1.3f;

    private float phase;

    /// <summary>Extra local offset/pitch applied by AI (wind-up, jab, dive).</summary>
    public Vector3 ExtraOffset { get; set; }
    public float ExtraPitch { get; set; }
    public float HoverHeight
    {
        get => hoverHeight;
        set => hoverHeight = value;
    }

    private void Awake()
    {
        phase = Random.value * 10f;
    }

    private void LateUpdate()
    {
        if (body == null)
        {
            return;
        }
        float t = Time.time + phase;
        body.localPosition = new Vector3(0f, hoverHeight + Mathf.Sin(t * bobSpeed) * bobAmplitude, 0f) + ExtraOffset;
        body.localRotation = Quaternion.Euler(ExtraPitch + Mathf.Sin(t * swaySpeed * 0.7f) * swayDegrees * 0.4f, 0f,
            Mathf.Sin(t * swaySpeed) * swayDegrees);
    }
}
