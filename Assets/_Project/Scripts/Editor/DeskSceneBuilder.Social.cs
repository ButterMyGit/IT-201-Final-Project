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

        // --- Mrs. Ruler: one briefing per zone.
        DialogueData ruler1 = Dialogue("MrsRuler_Zone1", "Mrs. Ruler",
            N("Psst! Down here, dear. Mrs. Ruler, straight edge of this homework sheet. The No. 2 pencils have revolted " +
              "and they're scribbling wrong answers all over the homework. Finals are tomorrow!",
                C("What do I have to do?", 1), C("How do I fight a pencil?", 2), C("Leave it to me.")),
            N("Every zone has a pencil cup spitting pencils out. Smash the cup, snap the zone's Captain, and erase every " +
              "last scribble. Do that and I'll lower my ruler so you can cross the trench.",
                C("And how do I fight them?", 2), C("Got it.")),
            N("Never ram a pencil on its point; hit it from the SIDE and it snaps. Space flips you into a Tumble Dash. " +
              "Shift brakes hard and scrubs scribbles out. Left click flicks a rubber crumb, right click lays tape, and Q " +
              "sends Grinder.",
                C("Thanks, Mrs. Ruler!")));

        DialogueData ruler2 = Dialogue("MrsRuler_Zone2", "Mrs. Ruler",
            N("The Coffee-Stained Desk. Careful: graphite slicks have no grip at all, and glue will stop you dead. " +
              "That sandpaper strip is a quick shortcut, but it sands you down.",
                C("Anyone friendly out here?", 1), C("What are Stabbers?", 2), C("On my way.")),
            N("The Highlighter Twins camp to the west. Keep their corner of the desk clean and they'll help you; " +
              "ram them and they'll turn on you.",
                C("What are Stabbers?", 2), C("Thanks.")),
            N("Stabbers dive from above. Watch for the dark shadow and get out of it! If one sticks you, tumble hard " +
              "or send Grinder to pry it out.",
                C("I'll keep moving.")));

        DialogueData ruler3 = Dialogue("MrsRuler_Zone3", "Mrs. Ruler",
            N("This is it, the Pencil Case. General Click is a mechanical pencil: snap his lead and he just clicks out " +
              "more. You'll have to snap him three times.",
                C("Any advice?", 1), C("Let's end this.")),
            N("Break his tip first, then hit him again before he clicks it back. Side hits, downhill rams, Grinder: " +
              "use everything. Good luck, eraser.",
                C("For the homework!")));

        // --- Stapleton the stapler: shopkeeper.
        DialogueData stapleton = Dialogue("Stapleton", "Stapleton",
            N("Stapleton's the name, stapling's the game. Got Shavings? Grinder makes 'em from pencils. I take 'em " +
              "for traps, Rubber and upgrades.",
                C("Show me the shop.", -1, DialogueAction.OpenShop), C("Any freebies?", 1), C("Just looking.")),
            N("Freebies? ...Fine. One roll of tape, on the house. Don't tell the Highlighters.",
                C("Thanks, Stapleton!", -1, DialogueAction.GiveTape)));

        // --- The Highlighter Twins: choices that change trust (Feature 15).
        DialogueData twins = Dialogue("HighlighterTwins", "The Highlighter Twins",
            N("Sunny (yellow)", "Ugh, graphite EVERYWHERE. Hey, you. Are you with the pencils?",
                C("I'm here to erase every last one of them.", 1, DialogueAction.TrustUp),
                C("What's it to you?", 2, DialogueAction.TrustDown),
                C("I could use some help.", 3)),
            N("Rosy (pink)", "Finally! Keep our corner clean and we'll mark every pencil for you. Maybe Stapleton will even " +
              "give you our friends' discount.",
                C("Deal.")),
            N("Rosy (pink)", "Rude. We'll be watching you, eraser. Ram us and you'll regret it.",
                C("...")),
            N("Sunny (yellow)", "Help? Earn it. Erase the scribbles around our camp and we'll talk.",
                C("I'll clean up.", -1, DialogueAction.TrustUp), C("Forget it.")));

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

    private static void AddEyes(Transform parent, Vector3 center, float spacing, float size)
    {
        Material white = ColorMat("EyeWhite", Color.white, 0.6f);
        Material black = ColorMat("EyePupil", Color.black, 0.6f);
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject eye = Prim(PrimitiveType.Sphere, "Eye", parent, center + new Vector3(side * spacing, 0f, 0f), Vector3.one * size, white, false);
            Prim(PrimitiveType.Sphere, "Pupil", eye.transform, new Vector3(0f, 0f, 0.38f), Vector3.one * 0.5f, black, false);
        }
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
        AddEyes(visual, new Vector3(0.1f, 5.2f, 0.15f), 0.28f, 0.38f);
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
        AddEyes(visual, new Vector3(0f, 1.55f, 1.7f), 0.3f, 0.4f);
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
            var twin = new GameObject(i == 0 ? "Sunny" : "Rosy").transform;
            twin.SetParent(visual, false);
            twin.localPosition = new Vector3(i == 0 ? -1.2f : 1.2f, 0f, 0f);
            Prim(PrimitiveType.Capsule, "Body", twin, new Vector3(0f, 1.8f, 0f), new Vector3(1.1f, 1.8f, 1.1f), i == 0 ? yellow : pink);
            Prim(PrimitiveType.Cylinder, "Cap", twin, new Vector3(0f, 3.6f, 0f), new Vector3(1.15f, 0.45f, 1.15f), cap, false);
            AddEyes(twin, new Vector3(0f, 2.6f, 0.5f), 0.22f, 0.32f);
        }
        return AttachNpc(root, visual, "the Highlighter Twins", dialogue, 7f);
    }
}
