using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Feature 13 (Social, core): scripted NPC dialogue. Mrs. Ruler briefs each zone, Stapleton
/// the stapler runs the shop, and the Highlighter Twins have choices that matter (Feature 15).
/// </summary>
public static partial class DeskSceneBuilder
{
    private static NPC HighlighterTwinsNpc;
    private static readonly Vector2 HighlighterCamp = new Vector2(-48f, -32f);

    private static DialogueData.Choice C(string text, int next = -1, DialogueAction action = DialogueAction.None) =>
        new DialogueData.Choice { text = text, next = next, action = action };

    private static DialogueData.Node N(string text, params DialogueData.Choice[] choices) =>
        new DialogueData.Node { text = text, choices = new List<DialogueData.Choice>(choices) };

    private static DialogueData.Node N(string speaker, string text, params DialogueData.Choice[] choices) =>
        new DialogueData.Node { speaker = speaker, text = text, choices = new List<DialogueData.Choice>(choices) };

    private static DialogueData Dialogue(string file, string speaker, params DialogueData.Node[] nodes)
    {
        string path = Root + "/Dialogue/" + file + ".asset";
        if (!AssetDatabase.IsValidFolder(Root + "/Dialogue"))
        {
            AssetDatabase.CreateFolder(Root, "Dialogue");
        }
        var data = AssetDatabase.LoadAssetAtPath<DialogueData>(path);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<DialogueData>();
            AssetDatabase.CreateAsset(data, path);
        }
        data.speaker = speaker;
        data.nodes = new List<DialogueData.Node>(nodes);
        EditorUtility.SetDirty(data);
        return data;
    }

    private static void BuildSocialSection()
    {
        GameObject.FindAnyObjectByType<GameManager>().gameObject.AddComponent<DialogueRunner>();
        GameObject.FindAnyObjectByType<GameManager>().gameObject.AddComponent<ReportCard>(); // Feature 9

        // --- Mrs. Ruler: one briefing per zone. Dry, tired, twelve inches of patience.
        DialogueData ruler1 = Dialogue("MrsRuler_Zone1", "Mrs. Ruler",
            N("Down here. Mrs. Ruler. Twelve inches of experience. The No. 2 pencils are rewriting tonight's " +
              "homework. Badly. Finals are tomorrow, so naturally this is happening now.",
                C("What do I have to do?", 1), C("How do I fight a pencil?", 2), C("I'll handle it.")),
            N("Each zone has a pencil cup producing pencils. Break the cup, snap the zone's Captain, and erase " +
              "every scribble. Then I lie down across the trench and you walk on me. It's fine. It's what I'm for.",
                C("And the fighting part?", 2), C("Understood.")),
            N("Hit pencils from the side. The pointy end is pointy; that's the whole design. Space is a Tumble Dash. " +
              "Shift brakes and scrubs out whatever you're sitting on. Left click flicks a crumb, right click lays " +
              "tape, Q sends the Grinder. Hold Tab if you forget. You will.",
                C("Thank you, Mrs. Ruler.")));

        DialogueData ruler2 = Dialogue("MrsRuler_Zone2", "Mrs. Ruler",
            N("The Coffee-Stained Desk. Nobody has wiped it since September. Graphite spills have no grip, glue " +
              "holds on to you, and the sandpaper strip is faster if you don't mind being filed down.",
                C("Anyone friendly out here?", 1), C("What are Stabbers?", 2), C("Noted.")),
            N("The Highlighter Twins camp to the west. Keep their corner clean and they'll mark pencils for you. " +
              "Ram them and they'll mark you instead. They take marking very seriously.",
                C("What are Stabbers?", 2), C("Thanks.")),
            N("Stabbers drop from above. You'll see a shadow first. Move out of the shadow; that's the entire " +
              "strategy. If one sticks you anyway, tumble hard or send the Grinder to pry it out.",
                C("Move out of the shadow. Got it.")));

        DialogueData ruler3 = Dialogue("MrsRuler_Zone3", "Mrs. Ruler",
            N("The Pencil Case. General Click lives here. He's a mechanical pencil, so when you snap his lead he " +
              "clicks out more. Three times. He's very proud of it.",
                C("Any advice?", 1), C("Let's get this over with.")),
            N("Snap the tip, then hit him again before he clicks. Side hits, downhill rams, the Grinder, all of it. " +
              "I'd help, but I'm a ruler.",
                C("For the homework.")));

        // --- Stapleton the stapler: shopkeeper. Transactional.
        DialogueData stapleton = Dialogue("Stapleton", "Stapleton",
            N("Stapleton. I sell things. You pay in Shavings, which the Grinder makes out of pencils. " +
              "Traps, Rubber, upgrades. No haggling, I'm bolted down.",
                C("Show me what you've got.", -1, DialogueAction.OpenShop), C("Anything free?", 1), C("Just looking.")),
            N("Free. ...One roll of tape. It's slightly dented. Don't make it a habit.",
                C("Thanks, Stapleton.", -1, DialogueAction.GiveTape)));

        // --- The Highlighter Twins: choices that change trust (Feature 15).
        DialogueData twins = Dialogue("HighlighterTwins", "The Highlighter Twins",
            N("The yellow one", "Graphite. On everything. Are you with the pencils?",
                C("I'm here to erase all of them.", 1, DialogueAction.TrustUp),
                C("Who's asking?", 2, DialogueAction.TrustDown),
                C("I could use some help.", 3)),
            N("The pink one", "Good. Keep our corner clean and we'll highlight every pencil out there. Stapleton might " +
              "even give you our discount. He likes us. Mostly.",
                C("Deal.")),
            N("The pink one", "We're asking. And we'll remember. Ram us and you'll be very visible for the rest of the night.",
                C("Noted.")),
            N("The yellow one", "Help costs. Erase the scribbles around our camp and then we'll talk.",
                C("I'll clean up.", -1, DialogueAction.TrustUp), C("No thanks.")));
        Material rulerMat = ColorMat("MrsRuler", new Color(0.93f, 0.86f, 0.55f), 0.5f);
        Material ink = ColorMat("RulerInk", new Color(0.1f, 0.1f, 0.12f), 0.2f);
        BuildMrsRuler(ruler1, new Vector2(PlayerSpawn.x + 7f, PlayerSpawn.y + 5f), rulerMat, ink);
        BuildMrsRuler(ruler2, new Vector2(7f, RidgeZ[0] + 12f), rulerMat, ink);
        BuildMrsRuler(ruler3, new Vector2(7f, RidgeZ[1] + 12f), rulerMat, ink);

        BuildStapleton(stapleton, new Vector2(-12f, PlayerSpawn.y + 8f));
        BuildStapleton(stapleton, new Vector2(-12f, RidgeZ[0] + 14f));

        HighlighterTwinsNpc = BuildHighlighterTwins(twins, HighlighterCamp);
    }

    private static GameObject NpcRoot(string name, Vector2 xz, out Transform visual)
    {
        var root = new GameObject(name);
        root.transform.position = GroundPoint(xz.x, xz.y);
        visual = new GameObject("Visual").transform;
        visual.SetParent(root.transform, false);
        return root;
    }

    private static NPC AttachNpc(GameObject root, Transform visual, string displayName, DialogueData dialogue, float radius)
    {
        var npc = root.AddComponent<NPC>();
        SetSerialized(npc, "displayName", displayName);
        SetSerialized(npc, "dialogue", dialogue);
        SetSerialized(npc, "visual", visual);
        SetSerialized(npc, "radius", radius);
        return npc;
    }

    private static void BuildMrsRuler(DialogueData dialogue, Vector2 xz, Material rulerMat, Material ink)
    {
        GameObject root = NpcRoot("MrsRuler", xz, out Transform visual);
        Prim(PrimitiveType.Cube, "Ruler", visual, new Vector3(0f, 3f, 0f), new Vector3(1.4f, 6f, 0.25f), rulerMat);
        for (int i = 0; i < 12; i++)
        {
            float w = i % 4 == 0 ? 0.5f : 0.25f;
            Prim(PrimitiveType.Cube, "Tick" + i, visual, new Vector3(-0.7f + w * 0.5f, 0.4f + i * 0.4f, 0.13f), new Vector3(w, 0.04f, 0.02f), ink, false);
        }
        // Reading glasses.
        Prim(PrimitiveType.Cube, "Glasses", visual, new Vector3(0.1f, 5.2f, 0.36f), new Vector3(1.1f, 0.06f, 0.04f), ink, false);
        AttachNpc(root, visual, "Mrs. Ruler", dialogue, 6f);
    }

    private static void BuildStapleton(DialogueData dialogue, Vector2 xz)
    {
        Material red = ColorMat("StaplerRed", new Color(0.8f, 0.12f, 0.12f), 0.6f);
        Material metal = ColorMat("StaplerMetal", new Color(0.6f, 0.62f, 0.66f), 0.85f);
        GameObject root = NpcRoot("Stapleton", xz, out Transform visual);
        Prim(PrimitiveType.Cube, "Base", visual, new Vector3(0f, 0.25f, 0f), new Vector3(1.6f, 0.5f, 5f), metal);
        Prim(PrimitiveType.Cube, "Top", visual, new Vector3(0f, 1.05f, -0.2f), new Vector3(1.4f, 0.8f, 4.6f), red, false, new Vector3(-6f, 0f, 0f));
        Prim(PrimitiveType.Cylinder, "Hinge", visual, new Vector3(0f, 0.75f, -2.3f), new Vector3(0.6f, 0.75f, 0.6f), metal, false, new Vector3(0f, 0f, 90f));
        var npc = AttachNpc(root, visual, "Stapleton", dialogue, 6f);
        root.AddComponent<ShopKeeper>();
    }

    private static NPC BuildHighlighterTwins(DialogueData dialogue, Vector2 xz)
    {
        Material yellow = ColorMat("HighlighterYellow", new Color(1f, 0.95f, 0.15f), 0.7f);
        Material pink = ColorMat("HighlighterPink", new Color(1f, 0.35f, 0.75f), 0.7f);
        Material cap = ColorMat("HighlighterCap", new Color(0.15f, 0.15f, 0.15f), 0.5f);
        GameObject root = NpcRoot("HighlighterTwins", xz, out Transform visual);
        for (int i = 0; i < 2; i++)
        {
            var twin = new GameObject(i == 0 ? "Yellow" : "Pink").transform;
            twin.SetParent(visual, false);
            twin.localPosition = new Vector3(i == 0 ? -1.2f : 1.2f, 0f, 0f);
            Prim(PrimitiveType.Capsule, "Body", twin, new Vector3(0f, 1.8f, 0f), new Vector3(1.1f, 1.8f, 1.1f), i == 0 ? yellow : pink);
            Prim(PrimitiveType.Cylinder, "Cap", twin, new Vector3(0f, 3.6f, 0f), new Vector3(1.15f, 0.45f, 1.15f), cap, false);
        }
        return AttachNpc(root, visual, "the Highlighter Twins", dialogue, 7f);
    }
}
