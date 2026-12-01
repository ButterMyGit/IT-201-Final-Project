using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Feature 9 (Progression, additional): report card. Each cleared zone is graded A to F on time,
/// Rubber lost and how high its Scribble Meter got. Grades earn Gold Stars (A 3, B 2, C 1) that
/// unlock upgrades: Crumb Spread, Bounce Hop and Grinder Speed.
/// </summary>
public class ReportCard : MonoBehaviour
{
    public static ReportCard Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    [Tooltip("Par time in seconds for zones 1, 2 and 3.")]
    [SerializeField] private float[] parSeconds = { 150f, 210f, 240f };
    [SerializeField] private int upgradeCost = 2;

    private struct Result
    {
        public int Zone;
        public string ZoneName;
        public float Seconds;
        public float RubberLost;
        public float PeakScribble;
        public int Score;
        public string Grade;
        public int Stars;
    }

    private readonly List<Result> results = new List<Result>();
    private readonly Dictionary<Zone, float> lossAtEntry = new Dictionary<Zone, float>();
    private readonly Dictionary<Zone, float> peakFill = new Dictionary<Zone, float>();
    private bool menuOpen;
    private string menuMessage;
    private Result shown;

    public int Stars { get; private set; }
    public bool CrumbSpread { get; private set; }
    public bool BounceHop { get; private set; }
    public bool GrinderSpeed { get; private set; }

    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable()
    {
        Zone.AnyEntered += OnZoneEntered;
        Zone.AnyCleared += OnZoneCleared;
    }

    private void OnDisable()
    {
        Zone.AnyEntered -= OnZoneEntered;
        Zone.AnyCleared -= OnZoneCleared;
    }

    private void OnZoneEntered(Zone zone)
    {
        lossAtEntry[zone] = EraserRubber.Player != null ? EraserRubber.Player.LossCounter : 0f;
        peakFill[zone] = 0f;
    }

    private void Update()
    {
        foreach (Zone zone in Zone.All)
        {
            if (zone.IsActive && peakFill.TryGetValue(zone, out float peak) && zone.ScribbleFill > peak)
            {
                peakFill[zone] = zone.ScribbleFill;
            }
        }
        HUD.Instance?.SetStat("stars", $"Gold Stars: {Stars}");

        if (menuOpen)
        {
            HandleMenu();
        }
    }

    private void OnZoneCleared(Zone zone)
    {
        Result result = Grade(zone);
        results.Add(result);
        Stars += result.Stars;
        if (!zone.IsFinalZone)
        {
            OpenMenu(result);
        }
    }

    private Result Grade(Zone zone)
    {
        float seconds = zone.ClearedAt - zone.EnteredAt;
        float lost = (EraserRubber.Player != null ? EraserRubber.Player.LossCounter : 0f) - lossAtEntry.GetValueOrDefault(zone);
        float peak = peakFill.GetValueOrDefault(zone);
        float par = parSeconds[Mathf.Clamp(zone.Number - 1, 0, parSeconds.Length - 1)];

        float timePenalty = Mathf.Clamp((seconds - par) / 5f, 0f, 35f);
        float rubberPenalty = Mathf.Clamp(lost * 0.4f, 0f, 35f);
        float scribblePenalty = peak * 40f;
        int score = Mathf.Clamp(Mathf.RoundToInt(100f - timePenalty - rubberPenalty - scribblePenalty), 0, 100);
        string grade = score >= 85 ? "A" : score >= 70 ? "B" : score >= 55 ? "C" : score >= 40 ? "D" : "F";
        int stars = grade == "A" ? 3 : grade == "B" ? 2 : grade == "C" ? 1 : 0;
        return new Result
        {
            Zone = zone.Number,
            ZoneName = zone.ZoneName,
            Seconds = seconds,
            RubberLost = lost,
            PeakScribble = peak,
            Score = score,
            Grade = grade,
            Stars = stars,
        };
    }

    private void OpenMenu(Result result)
    {
        shown = result;
        menuOpen = true;
        menuMessage = result.Stars > 0 ? $"{result.Stars} Gold Star{(result.Stars > 1 ? "s" : "")}. Try not to let it go to your head." : "No stars. The rubric was very clear.";
        DialogueRunner.ReportCardMenuOpen = true;
        DialogueRunner.LockPlayer(true);
        Time.timeScale = 0f;
        Refresh();
    }

    private void CloseMenu()
    {
        menuOpen = false;
        DialogueRunner.ReportCardMenuOpen = false;
        HUD.Instance?.HidePanel();
        if (GameManager.Instance == null || !GameManager.Instance.IsOver)
        {
            Time.timeScale = 1f;
        }
        if (!DialogueRunner.MenuOpen)
        {
            DialogueRunner.LockPlayer(false);
        }
    }

    private void HandleMenu()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }
        if (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
        {
            CloseMenu();
            return;
        }
        for (int i = 0; i < 3; i++)
        {
            if (keyboard[Key.Digit1 + i].wasPressedThisFrame || keyboard[Key.Numpad1 + i].wasPressedThisFrame)
            {
                BuyUpgrade(i);
            }
        }
    }

    /// <summary>0 = Crumb Spread, 1 = Bounce Hop, 2 = Grinder Speed. Also used by tests.</summary>
    public bool BuyUpgrade(int index)
    {
        bool owned = index == 0 ? CrumbSpread : index == 1 ? BounceHop : GrinderSpeed;
        if (owned)
        {
            menuMessage = "You already have that upgrade.";
        }
        else if (Stars < upgradeCost)
        {
            menuMessage = $"That upgrade costs {upgradeCost} Gold Stars.";
        }
        else
        {
            Stars -= upgradeCost;
            GameObject player = EraserRubber.Player != null ? EraserRubber.Player.gameObject : null;
            switch (index)
            {
                case 0:
                    CrumbSpread = true;
                    Camera.main.GetComponent<ClickSpawner>().CrumbsPerShot = 3;
                    menuMessage = "Crumb Spread. Each Crumb Shot now fires three crumbs.";
                    break;
                case 1:
                    BounceHop = true;
                    if (player != null && player.TryGetComponent(out TumbleDash dash))
                    {
                        dash.BounceHop = 4.5f;
                    }
                    menuMessage = "Bounce Hop. Tumble Dashes now leave the ground a little.";
                    break;
                default:
                    GrinderSpeed = true;
                    if (GrinderPet.Instance != null)
                    {
                        GrinderPet.Instance.SpeedMultiplier = 1.6f;
                    }
                    menuMessage = "Grinder Speed. The Grinder flies and grinds 60% faster. It did not ask for this.";
                    break;
            }
            Refresh();
            return true;
        }
        Refresh();
        return false;
    }

    private void Refresh()
    {
        var body = new StringBuilder();
        body.Append($"<b>Grade: <size=56>{shown.Grade}</size></b>   (score {shown.Score}/100)\n");
        body.Append($"Time {shown.Seconds:0}s · Rubber lost {shown.RubberLost:0} · Scribble Meter peak {shown.PeakScribble * 100f:0}%\n");
        body.Append($"{menuMessage}\n\n<b>Gold Stars: {Stars}</b>   Spend {upgradeCost} on an upgrade:\n");
        body.Append($"<b>[1]</b> Crumb Spread {(CrumbSpread ? "(OWNED)" : "")}  <i>three crumbs per shot</i>\n");
        body.Append($"<b>[2]</b> Bounce Hop {(BounceHop ? "(OWNED)" : "")}  <i>dashes bounce higher</i>\n");
        body.Append($"<b>[3]</b> Grinder Speed {(GrinderSpeed ? "(OWNED)" : "")}  <i>Grinder flies and grinds faster</i>\n\n");
        body.Append("<i>[E] Continue</i>");
        HUD.Instance?.ShowPanel($"Report card · Zone {shown.Zone}: {shown.ZoneName}", body.ToString());
    }

    /// <summary>Every zone's grade, for the win screen.</summary>
    public string Summary()
    {
        var text = new StringBuilder("\n\n<b>Report card</b>\n");
        foreach (Result r in results)
        {
            text.Append($"Zone {r.Zone} ({r.ZoneName}): <b>{r.Grade}</b>  ({r.Score}/100)\n");
        }
        return text.ToString();
    }
}
