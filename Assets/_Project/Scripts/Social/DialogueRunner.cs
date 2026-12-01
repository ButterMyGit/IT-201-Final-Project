using System;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Plays <see cref="DialogueData"/> in the HUD panel. Number keys pick choices; E, Enter or Space
/// continue lines without choices; Esc leaves. Also owns the E-to-interact prompt for the nearest
/// <see cref="Interactable"/>. Movement is locked while a conversation or the shop is open.
/// </summary>
public class DialogueRunner : MonoBehaviour
{
    public static DialogueRunner Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        ActionTriggered = null;
    }

    /// <summary>(action, the NPC that was talking) — Feature 15 listens for trust changes.</summary>
    public static event Action<DialogueAction, NPC> ActionTriggered;

    private DialogueData data;
    private NPC npc;
    private int node;
    private int closedFrame = -1;
    private bool freeTapeGiven;

    public bool IsOpen => data != null;
    /// <summary>True while any menu (dialogue, shop, report card) has the keyboard.</summary>
    public static bool MenuOpen => (Instance != null && Instance.IsOpen) || ShopKeeper.IsAnyOpen || ReportCardMenuOpen;
    /// <summary>Set by the report card (Feature 9).</summary>
    public static bool ReportCardMenuOpen { get; set; }

    private void Awake()
    {
        Instance = this;
    }

    public void Open(DialogueData dialogue, NPC speaker)
    {
        if (dialogue == null || dialogue.nodes.Count == 0)
        {
            return;
        }
        data = dialogue;
        npc = speaker;
        node = 0;
        LockPlayer(true);
        Show();
    }

    public void Close()
    {
        data = null;
        npc = null;
        closedFrame = Time.frameCount;
        HUD.Instance?.HidePanel();
        if (!MenuOpen)
        {
            LockPlayer(false);
        }
    }

    public bool JustClosed => Time.frameCount - closedFrame <= 1;

    private void Update()
    {
        if (IsOpen)
        {
            HandleDialogueInput();
        }
        else if (!MenuOpen && !JustClosed && !ShopKeeper.JustClosed)
        {
            HandleInteractPrompt();
        }
    }

    private void HandleDialogueInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }
        DialogueData.Node current = data.nodes[node];
        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            Close();
            return;
        }

        if (current.choices.Count == 0)
        {
            if (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
            {
                Goto(node + 1 < data.nodes.Count ? node + 1 : -1);
            }
            return;
        }

        for (int i = 0; i < current.choices.Count && i < 9; i++)
        {
            if (keyboard[Key.Digit1 + i].wasPressedThisFrame || keyboard[Key.Numpad1 + i].wasPressedThisFrame)
            {
                Choose(current.choices[i]);
                return;
            }
        }
    }

    /// <summary>Picks a choice (also used by tests).</summary>
    public void Choose(DialogueData.Choice choice)
    {
        NPC speaker = npc;
        Goto(choice.next);
        if (choice.action != DialogueAction.None)
        {
            RunAction(choice.action, speaker);
        }
    }

    private void Goto(int next)
    {
        if (next < 0 || next >= data.nodes.Count)
        {
            Close();
            return;
        }
        node = next;
        Show();
    }

    private void RunAction(DialogueAction action, NPC speaker)
    {
        switch (action)
        {
            case DialogueAction.OpenShop:
                if (speaker != null && speaker.TryGetComponent(out ShopKeeper shop))
                {
                    if (IsOpen)
                    {
                        Close();
                    }
                    shop.Open();
                }
                break;
            case DialogueAction.GiveTape:
                if (!freeTapeGiven)
                {
                    freeTapeGiven = true;
                    PlayerInventory.Instance?.AddTapes(1);
                    HUD.Instance?.Toast("+1 Tape Trap");
                }
                else
                {
                    HUD.Instance?.Toast("\"One free roll per eraser. I keep records.\"");
                }
                break;
        }
        ActionTriggered?.Invoke(action, speaker);
    }

    private void Show()
    {
        DialogueData.Node current = data.nodes[node];
        var body = new StringBuilder(current.text);
        body.Append("\n\n");
        if (current.choices.Count == 0)
        {
            body.Append("<i>[E] Continue</i>");
        }
        for (int i = 0; i < current.choices.Count; i++)
        {
            body.Append($"<b>[{i + 1}]</b> {current.choices[i].text}\n");
        }
        string speaker = string.IsNullOrEmpty(current.speaker) ? data.speaker : current.speaker;
        HUD.Instance?.ShowPanel(speaker, body.ToString());
    }

    private void HandleInteractPrompt()
    {
        Transform player = GameManager.Instance != null ? GameManager.Instance.PlayerTransform : null;
        if (player == null || GameManager.Instance.IsOver)
        {
            HUD.Instance?.SetPrompt(null);
            return;
        }
        Interactable nearest = null;
        float best = float.MaxValue;
        foreach (Interactable candidate in Interactable.All)
        {
            if (candidate == null || !candidate.CanInteract)
            {
                continue;
            }
            float d = Vector3.Distance(candidate.transform.position, player.position);
            if (d < candidate.Radius && d < best)
            {
                best = d;
                nearest = candidate;
            }
        }
        HUD.Instance?.SetPrompt(nearest != null ? $"[E] {nearest.Prompt}" : null);
        Keyboard keyboard = Keyboard.current;
        if (nearest != null && keyboard != null && keyboard.eKey.wasPressedThisFrame)
        {
            nearest.Interact();
        }
    }

    public static void LockPlayer(bool locked)
    {
        if (EraserRubber.Player != null && EraserRubber.Player.TryGetComponent(out EraserPlayerController controller))
        {
            controller.InputLocked = locked;
        }
    }
}
