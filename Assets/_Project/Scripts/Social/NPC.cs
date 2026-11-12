using UnityEngine;

/// <summary>A talking desk object (Mrs. Ruler, Stapleton, the Highlighter Twins).</summary>
public class NPC : Interactable
{
    [SerializeField] private string displayName = "Mrs. Ruler";
    [SerializeField] private DialogueData dialogue;
    [Tooltip("Turns to face the eraser when it is near.")]
    [SerializeField] private bool facePlayer = true;
    [SerializeField] private Transform visual;

    public string DisplayName => displayName;
    public DialogueData Dialogue
    {
        get => dialogue;
        set => dialogue = value;
    }

    public override string Prompt => $"Talk to {displayName}";

    /// <summary>Hostile Highlighters (Feature 15) won't talk.</summary>
    public override bool CanInteract => !TryGetComponent(out HighlighterCamp camp) || !camp.IsHostile;

    public override void Interact()
    {
        DialogueRunner.Instance?.Open(dialogue, this);
    }

    private void Update()
    {
        Transform player = GameManager.Instance != null ? GameManager.Instance.PlayerTransform : null;
        if (!facePlayer || visual == null || player == null)
        {
            return;
        }
        Vector3 to = player.position - transform.position;
        to.y = 0f;
        if (to.magnitude < Radius * 2.5f && to.sqrMagnitude > 0.01f)
        {
            visual.rotation = Quaternion.Slerp(visual.rotation, Quaternion.LookRotation(to), Time.deltaTime * 4f);
        }
        visual.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(Time.time * 2f)) * 0.08f, 0f);
    }
}
