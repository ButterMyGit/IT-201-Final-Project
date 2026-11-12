using System;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Stapleton's shop: spend Shavings (Feature 11) on Tape Traps, Rubber and upgrades.
/// Prices drop when the Highlighter Twins trust you (Feature 15).
/// </summary>
[RequireComponent(typeof(NPC))]
public class ShopKeeper : MonoBehaviour
{
    private static ShopKeeper open;
    private static int closedFrame = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        open = null;
        closedFrame = -1;
        PriceMultiplier = 1f;
        Bought = new bool[8];
    }

    public static bool IsAnyOpen => open != null;
    public static bool JustClosed => Time.frameCount - closedFrame <= 1;
    /// <summary>Set by Highlighter trust (Feature 15).</summary>
    public static float PriceMultiplier { get; set; } = 1f;
    /// <summary>One-time upgrades bought so far (shared by every Stapleton).</summary>
    private static bool[] Bought = new bool[8];

    private enum Item
    {
        TapeTraps,
        Rubber,
        SharperCrumbs,
        QuickTumble,
        HardenedRubber,
    }

    private static readonly (Item item, string name, string description, int price, bool oneTime)[] Stock =
    {
        (Item.TapeTraps, "Tape Traps x2", "Snare pencils at chokepoints", 12, false),
        (Item.Rubber, "Rubber +30", "Patch yourself up", 15, false),
        (Item.SharperCrumbs, "Sharper Crumbs", "Crumb Shots deal 75% more damage", 35, true),
        (Item.QuickTumble, "Quick Tumble", "Tumble Dash recharges 35% faster", 35, true),
        (Item.HardenedRubber, "Hardened Rubber", "Rams deal 25% more damage", 45, true),
    };

    private string message;

    public void Open()
    {
        open = this;
        message = "\"Take your time. Staples aren't going anywhere.\"";
        DialogueRunner.LockPlayer(true);
        Refresh();
    }

    public void Close()
    {
        open = null;
        closedFrame = Time.frameCount;
        HUD.Instance?.HidePanel();
        if (!DialogueRunner.MenuOpen)
        {
            DialogueRunner.LockPlayer(false);
        }
    }

    private void Update()
    {
        if (open != this)
        {
            return;
        }
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }
        if (keyboard.escapeKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame)
        {
            Close();
            return;
        }
        for (int i = 0; i < Stock.Length; i++)
        {
            if (keyboard[Key.Digit1 + i].wasPressedThisFrame || keyboard[Key.Numpad1 + i].wasPressedThisFrame)
            {
                Buy(i);
            }
        }
    }

    public static int PriceOf(int index) => Mathf.CeilToInt(Stock[index].price * PriceMultiplier);

    /// <summary>Buys stock item <paramref name="index"/> (also used by tests).</summary>
    public bool Buy(int index)
    {
        var entry = Stock[index];
        int price = PriceOf(index);
        GrinderPet wallet = GrinderPet.Instance;
        if (entry.oneTime && Bought[index])
        {
            message = $"\"You already have {entry.name}.\"";
        }
        else if (wallet == null || !wallet.TrySpendShavings(price))
        {
            message = $"\"{entry.name} is {price} Shavings. Come back when Grinder's been busy.\"";
        }
        else
        {
            Apply(entry.item);
            if (entry.oneTime)
            {
                Bought[index] = true;
            }
            message = $"\"{entry.name}! Pleasure doing business.\" *ka-CHUNK*";
            Refresh();
            return true;
        }
        Refresh();
        return false;
    }

    private static void Apply(Item item)
    {
        GameObject player = EraserRubber.Player != null ? EraserRubber.Player.gameObject : null;
        switch (item)
        {
            case Item.TapeTraps:
                PlayerInventory.Instance?.AddTapes(2);
                break;
            case Item.Rubber:
                EraserRubber.Player?.Refill(30f, "shop");
                break;
            case Item.SharperCrumbs:
                Crumb.DamageMultiplier *= 1.75f;
                break;
            case Item.QuickTumble:
                if (player != null && player.TryGetComponent(out TumbleDash dash))
                {
                    dash.CooldownMultiplier *= 0.65f;
                }
                break;
            case Item.HardenedRubber:
                if (player != null && player.TryGetComponent(out EraserCombat combat))
                {
                    combat.DamageMultiplier *= 1.25f;
                }
                break;
        }
    }

    private void Refresh()
    {
        float shavings = GrinderPet.Instance != null ? GrinderPet.Instance.Shavings : 0f;
        var body = new StringBuilder();
        body.Append($"You have <b>{Mathf.FloorToInt(shavings)} Shavings</b>");
        if (PriceMultiplier < 1f)
        {
            body.Append($"  (Highlighter discount: {(1f - PriceMultiplier) * 100f:0}% off)");
        }
        body.Append("\n\n");
        for (int i = 0; i < Stock.Length; i++)
        {
            var entry = Stock[i];
            bool owned = entry.oneTime && Bought[i];
            body.Append($"<b>[{i + 1}]</b> {entry.name} - {(owned ? "OWNED" : PriceOf(i) + " Shavings")}   <i>{entry.description}</i>\n");
        }
        body.Append($"\n{message}\n\n<i>[E] Leave</i>");
        HUD.Instance?.ShowPanel("Stapleton's Supply Shop", body.ToString());
    }
}
