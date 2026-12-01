using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Code-built HUD so gameplay scripts can show bars, stats, toasts, prompts and panels
/// without hand-wired UI references. Lives on the HUD canvas next to the crosshair.
/// </summary>
[RequireComponent(typeof(Canvas))]
public class HUD : MonoBehaviour
{
    public static HUD Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    public class Bar
    {
        public RectTransform Fill;
        public Text Label;
        public GameObject Root;

        public void Set(float fraction, string text)
        {
            Fill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
            Label.text = text;
        }
    }

    private Font font;
    private RectTransform root;
    private readonly Dictionary<string, Bar> bars = new Dictionary<string, Bar>();
    private readonly Dictionary<string, Text> stats = new Dictionary<string, Text>();
    private Text toast;
    private float toastUntil;
    private Text prompt;
    private GameObject panel;
    private Text panelTitle;
    private Text panelBody;
    private GameObject endPanel;
    private Text endTitle;
    private Text endBody;
    private Image damageFlash;
    private GameObject controlsPanel;
    private GameObject notice;
    private Text noticeTitle;
    private Text noticeBody;
    private float noticeUntil;

    public const string ControlsText =
        "<b>WASD</b>   Move. Hard turns and sudden stops tip you over.\n" +
        "<b>Mouse</b>   Look around\n" +
        "<b>Space</b>   Tumble Dash. Rams hard and erases what you roll over.\n" +
        "<b>Shift</b>   Brake. Erases the scribble under you. Costs Rubber.\n" +
        "<b>Left click</b>   Crumb Shot (1 Rubber)\n" +
        "<b>Right click</b>   Lay a Tape Trap where you aim\n" +
        "<b>Q</b>   Send the Grinder at the pencil you aim at\n" +
        "<b>E</b>   Talk, shop, pull out pushpins\n" +
        "<b>R</b>   Allies: follow me / hold here\n" +
        "<b>1-5</b>   Dialogue, shop and upgrade choices\n" +
        "<b>Esc</b>   Free the cursor.  Click to take it back.";
    private float lastRubber = -1f;

    private void Awake()
    {
        Instance = this;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        root = (RectTransform)transform;

        var scaler = GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        damageFlash = CreateImage("DamageFlash", root, new Color(1f, 0.1f, 0.2f, 0f));
        Stretch(damageFlash.rectTransform);
        damageFlash.raycastTarget = false;

        toast = CreateText("Toast", root, 34, TextAnchor.MiddleCenter, FontStyle.Bold);
        Place(toast.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1400f, 60f));

        prompt = CreateText("Prompt", root, 30, TextAnchor.MiddleCenter, FontStyle.Bold);
        Place(prompt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 140f), new Vector2(1200f, 50f));

        panel = CreatePanel("Panel", new Vector2(1100f, 560f), out panelTitle, out panelBody);
        endPanel = CreatePanel("EndPanel", new Vector2(1100f, 520f), out endTitle, out endBody);
        endTitle.fontSize = 64;
        panel.SetActive(false);
        endPanel.SetActive(false);

        // Hold Tab for every keybind. A dim reminder sits in the corner the whole game.
        controlsPanel = CreatePanel("ControlsPanel", new Vector2(1100f, 640f), out Text controlsTitle, out Text controlsBody);
        controlsTitle.text = "Controls";
        controlsBody.text = ControlsText;
        controlsBody.fontSize = 30;
        controlsPanel.SetActive(false);
        Text hint = CreateText("ControlsHint", root, 22, TextAnchor.LowerLeft, FontStyle.Normal);
        Place(hint.rectTransform, new Vector2(0f, 0f), new Vector2(30f + 200f, 30f), new Vector2(400f, 30f));
        hint.color = new Color(1f, 1f, 1f, 0.6f);
        hint.text = "Hold Tab for controls";

        // Short info card on the right (ally rescued, etc.). Does not pause the game.
        notice = CreatePanel("Notice", new Vector2(620f, 330f), out noticeTitle, out noticeBody);
        ((RectTransform)notice.transform).anchorMin = ((RectTransform)notice.transform).anchorMax = new Vector2(1f, 0.5f);
        ((RectTransform)notice.transform).anchoredPosition = new Vector2(-30f - 310f, -40f);
        noticeTitle.fontSize = 32;
        noticeTitle.rectTransform.sizeDelta = new Vector2(-40f, 50f);
        noticeBody.fontSize = 24;
        noticeBody.rectTransform.offsetMin = new Vector2(28f, 20f);
        noticeBody.rectTransform.offsetMax = new Vector2(-28f, -80f);
        notice.SetActive(false);
        // Fixed bar order: Rubber, Scribble Meter, Grinder charge, Highlighter trust.
        GetBar("rubber", new Color(1f, 0.45f, 0.62f));
        GetBar("scribble", new Color(0.35f, 0.35f, 0.4f)).Set(0f, "Scribble Meter");
        GetBar("grinder", new Color(0.45f, 0.65f, 0.95f)).Set(0f, "Grinder");
        GetBar("trust", new Color(1f, 0.9f, 0.2f)).Set(0.5f, "Highlighter trust");
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        bool showControls = keyboard != null && keyboard.tabKey.isPressed && !endPanel.activeSelf;
        if (controlsPanel.activeSelf != showControls)
        {
            controlsPanel.SetActive(showControls);
        }
        if (notice.activeSelf && Time.unscaledTime > noticeUntil)
        {
            notice.SetActive(false);
        }

        if (toast.text.Length > 0 && Time.unscaledTime > toastUntil)
        {
            toast.text = string.Empty;
        }

        EraserRubber rubber = EraserRubber.Player;
        if (rubber != null)
        {
            GetBar("rubber", new Color(1f, 0.45f, 0.62f)).Set(rubber.Fraction, $"Rubber {rubber.Current:0}/{rubber.Max:0}");
            if (lastRubber >= 0f && rubber.Current < lastRubber - 2.5f)
            {
                damageFlash.color = new Color(1f, 0.1f, 0.2f, 0.35f);
            }
            lastRubber = rubber.Current;
        }

        Color flash = damageFlash.color;
        flash.a = Mathf.MoveTowards(flash.a, 0f, Time.unscaledDeltaTime * 1.5f);
        damageFlash.color = flash;
    }

    // ---------- Public API ----------

    /// <summary>Gets (or creates) a labelled bar in the top-left column.</summary>
    public Bar GetBar(string id, Color color)
    {
        if (bars.TryGetValue(id, out Bar bar))
        {
            return bar;
        }

        int index = bars.Count;
        var background = CreateImage("Bar_" + id, root, new Color(0f, 0f, 0f, 0.55f));
        Place(background.rectTransform, new Vector2(0f, 1f), new Vector2(30f + 230f, -40f - index * 52f), new Vector2(460f, 40f));
        var fill = CreateImage("Fill", background.rectTransform, color);
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = Vector2.one;
        fill.rectTransform.offsetMin = new Vector2(3f, 3f);
        fill.rectTransform.offsetMax = new Vector2(-3f, -3f);
        Text label = CreateText("Label", background.rectTransform, 24, TextAnchor.MiddleLeft, FontStyle.Bold);
        Stretch(label.rectTransform);
        label.rectTransform.offsetMin = new Vector2(12f, 0f);

        bar = new Bar { Fill = fill.rectTransform, Label = label, Root = background.gameObject };
        bars[id] = bar;
        return bar;
    }

    /// <summary>Sets a line in the top-right stat column (created on first use).</summary>
    public void SetStat(string id, string text)
    {
        if (!stats.TryGetValue(id, out Text line))
        {
            line = CreateText("Stat_" + id, root, 28, TextAnchor.MiddleRight, FontStyle.Bold);
            Place(line.rectTransform, new Vector2(1f, 1f), new Vector2(-30f - 300f, -40f - stats.Count * 40f), new Vector2(600f, 38f));
            stats[id] = line;
        }
        line.text = text;
    }

    public void Toast(string message, float seconds = 2.5f)
    {
        toast.text = message;
        toastUntil = Time.unscaledTime + seconds;
    }

    public void SetPrompt(string message)
    {
        prompt.text = message ?? string.Empty;
    }

    public bool PanelOpen => panel.activeSelf;

    public void ShowPanel(string title, string body)
    {
        panelTitle.text = title;
        panelBody.text = body;
        panel.SetActive(true);
    }

    /// <summary>A short info card on the right side that closes itself.</summary>
    public void ShowNotice(string title, string body, float seconds = 9f)
    {
        noticeTitle.text = title;
        noticeBody.text = body;
        noticeUntil = Time.unscaledTime + seconds;
        notice.SetActive(true);
    }

    public void HidePanel()
    {
        panel.SetActive(false);
    }

    public void ShowEnd(string title, string body)
    {
        panel.SetActive(false);
        notice.SetActive(false);
        endTitle.text = title;
        endBody.text = body;
        endPanel.SetActive(true);
    }

    // ---------- Builders ----------

    private GameObject CreatePanel(string name, Vector2 size, out Text title, out Text body)
    {
        Image background = CreateImage(name, root, new Color(0.08f, 0.07f, 0.1f, 0.88f));
        Place(background.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, size);

        title = CreateText("Title", background.rectTransform, 44, TextAnchor.UpperCenter, FontStyle.Bold);
        title.rectTransform.anchorMin = new Vector2(0f, 1f);
        title.rectTransform.anchorMax = new Vector2(1f, 1f);
        title.rectTransform.pivot = new Vector2(0.5f, 1f);
        title.rectTransform.sizeDelta = new Vector2(-60f, 80f);
        title.rectTransform.anchoredPosition = new Vector2(0f, -25f);
        title.color = new Color(1f, 0.8f, 0.4f);

        body = CreateText("Body", background.rectTransform, 28, TextAnchor.UpperLeft, FontStyle.Normal);
        Stretch(body.rectTransform);
        body.rectTransform.offsetMin = new Vector2(40f, 30f);
        body.rectTransform.offsetMax = new Vector2(-40f, -115f);
        return background.gameObject;
    }

    private Image CreateImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private Text CreateText(string name, Transform parent, int size, TextAnchor anchor, FontStyle style)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline));
        go.transform.SetParent(parent, false);
        var text = go.GetComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.alignment = anchor;
        text.fontStyle = style;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        go.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        return text;
    }

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
