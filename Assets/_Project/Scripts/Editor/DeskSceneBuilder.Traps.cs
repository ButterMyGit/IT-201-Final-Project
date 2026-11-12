using UnityEngine;

/// <summary>
/// Feature 6 (Tactical, additional): terrain and traps. Downhill rams (EraserCombat), a sandpaper
/// shortcut across the Coffee-Stained Desk, and Tape Traps placed with right click.
/// </summary>
public static partial class DeskSceneBuilder
{
    private static GameObject TapeTrapPrefab;

    private static void BuildTrapsSection()
    {
        PlayerObject.AddComponent<PlayerInventory>();

        // Tape Trap: a square of silver tape with a small roll on top.
        Material tape = ColorMat("DuctTape", new Color(0.7f, 0.72f, 0.75f), 0.65f);
        Material roll = ColorMat("TapeRollCore", new Color(0.55f, 0.42f, 0.28f), 0.3f);
        var trap = new GameObject("TapeTrap");
        var visual = new GameObject("Visual").transform;
        visual.SetParent(trap.transform, false);
        Prim(PrimitiveType.Cube, "StripA", visual, new Vector3(0f, 0.03f, 0f), new Vector3(3.2f, 0.04f, 1.1f), tape, false);
        Prim(PrimitiveType.Cube, "StripB", visual, new Vector3(0f, 0.05f, 0f), new Vector3(1.1f, 0.04f, 3.2f), tape, false, new Vector3(0f, 15f, 0f));
        Prim(PrimitiveType.Cylinder, "Roll", visual, new Vector3(1.2f, 0.3f, 1.2f), new Vector3(0.9f, 0.25f, 0.9f), tape, false);
        Prim(PrimitiveType.Cylinder, "RollCore", visual, new Vector3(1.2f, 0.31f, 1.2f), new Vector3(0.45f, 0.26f, 0.45f), roll, false);
        var trigger = trap.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(3.4f, 2.5f, 3.4f);
        trigger.center = new Vector3(0f, 1.2f, 0f);
        var tapeTrap = trap.AddComponent<TapeTrap>();
        SetSerialized(tapeTrap, "visual", visual);
        SetLayerRecursively(trap, 2);
        TapeTrapPrefab = SavePrefab(trap, "TapeTrap");

        // Right click now lays a Tape Trap instead of the Phase 0 PencilStake.
        ClickSpawner spawner = Camera.main.GetComponent<ClickSpawner>();
        SetSerialized(spawner, "raycastPrefab", TapeTrapPrefab);
        SetSerialized(spawner, "sinkDepth", 0f);

        BuildSandpaperShortcut();
    }

    /// <summary>A straight sandpaper strip from the zone 2 entrance toward the zone 3 bridge.</summary>
    private static void BuildSandpaperShortcut()
    {
        Material sand = ColorMat("Sandpaper", new Color(0.62f, 0.45f, 0.35f), 0.05f);
        Vector2 start = new Vector2(0f, RidgeZ[0] + 9f);
        Vector2 end = new Vector2(0f, RidgeZ[1] - 9f);
        var strip = new GameObject("SandpaperShortcut");
        float length = Vector2.Distance(start, end);
        int segments = Mathf.CeilToInt(length / 2f);
        for (int i = 0; i < segments; i++)
        {
            Vector2 xz = Vector2.Lerp(start, end, (i + 0.5f) / segments);
            Vector3 p = GroundPoint(xz.x, xz.y, 0.03f);
            Vector3 n = DeskTerrain.terrainData.GetInterpolatedNormal(
                (xz.x + TerrainSize * 0.5f) / TerrainSize, (xz.y + TerrainSize * 0.5f) / TerrainSize);
            GameObject seg = Prim(PrimitiveType.Cube, "Grit" + i, strip.transform, p, new Vector3(5f, 0.04f, length / segments + 0.3f),
                sand, false);
            seg.transform.rotation = Quaternion.FromToRotation(Vector3.up, n);
            seg.layer = 2;
        }
        Vector2 mid = (start + end) * 0.5f;
        var trigger = new GameObject("SandpaperTrigger");
        trigger.transform.SetParent(strip.transform, false);
        trigger.transform.position = GroundPoint(mid.x, mid.y, 2f);
        trigger.layer = 2;
        var box = trigger.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(5f, 10f, length);
        var zone = trigger.AddComponent<SurfaceZone>();
        SetSerialized(zone, "kind", SurfaceKind.Sandpaper);
    }
}
