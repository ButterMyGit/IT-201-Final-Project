using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Feature 7 (Progression, core): the desk is one terrain split into three zones by steep
/// ridges. Each ridge has a gap over a deep trench, guarded by a raised ruler that lowers
/// into a bridge when the zone before it is cleared.
/// </summary>
public static partial class DeskSceneBuilder
{
    private const float DeskBase = 8f;
    private static readonly float[] RidgeZ = { -45f, 40f };
    private const float RidgeHalfWidth = 5f;
    private const float RidgeSlope = 4f;
    private const float RidgeHeight = 16f;
    private const float GapHalfWidth = 10f;
    private const float TrenchHalfWidth = 8f;
    private const float TrenchHalfLength = 5f;
    private const float TrenchFloor = 0.5f;

    // (x, z, radius, height) per zone.
    private static readonly Vector4[] Hills =
    {
        // Zone 1: The Homework Margin (gentle).
        new Vector4(-48f, -100f, 16f, 6f),
        new Vector4(50f, -112f, 14f, 5f),
        new Vector4(-8f, -72f, 10f, 3f),
        new Vector4(55f, -62f, 14f, 6f),
        // Zone 2: The Coffee-Stained Desk.
        new Vector4(-62f, -8f, 18f, 8f),
        new Vector4(60f, -28f, 15f, 7f),
        new Vector4(2f, 12f, 12f, 4f),
        new Vector4(-18f, -26f, 9f, 3f),
        // Zone 3: The Pencil Case approach.
        new Vector4(-55f, 95f, 20f, 9f),
        new Vector4(62f, 60f, 14f, 6f),
        new Vector4(25f, 112f, 10f, 4f),
    };

    /// <summary>Desk height (world units) at (x, z).</summary>
    private static float DeskHeight(float x, float z)
    {
        float height = DeskBase + (Mathf.PerlinNoise(x * 0.035f + 11.3f, z * 0.035f + 7.1f) - 0.5f) * 1.2f;

        foreach (Vector4 hill in Hills)
        {
            float d = Vector2.Distance(new Vector2(x, z), new Vector2(hill.x, hill.y)) / hill.z;
            if (d < 1f)
            {
                float falloff = 0.5f * (1f + Mathf.Cos(d * Mathf.PI));
                float crumple = 0.75f + 0.5f * Mathf.PerlinNoise(x * 0.18f + hill.x, z * 0.18f + hill.y);
                height += hill.w * falloff * crumple;
            }
        }

        // Flat pads where the player and important props stand.
        height = Flatten(height, x, z, PlayerSpawn, 10f);
        height = Flatten(height, x, z, Zone1Cup, 7f);
        height = Flatten(height, x, z, Zone2Cup, 7f);
        height = Flatten(height, x, z, Zone3Cup, 7f);
        height = Flatten(height, x, z, GeneralClickSpot, 14f);

        // Zone ridges with a central gap over a trench.
        foreach (float rz in RidgeZ)
        {
            float dz = Mathf.Abs(z - rz);
            float ridge = Mathf.Clamp01((RidgeHalfWidth + RidgeSlope - dz) / RidgeSlope);
            float gapOpen = Mathf.Clamp01((Mathf.Abs(x) - (GapHalfWidth - 3f)) / 3f);
            height += RidgeHeight * Mathf.SmoothStep(0f, 1f, ridge) * gapOpen;

            if (Mathf.Abs(x) < TrenchHalfWidth && dz < TrenchHalfLength)
            {
                height = TrenchFloor;
            }
        }

        // Raised border so the eraser can't drive off the desk.
        float edge = Mathf.Min(TerrainSize * 0.5f - Mathf.Abs(x), TerrainSize * 0.5f - Mathf.Abs(z));
        height += 18f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((12f - edge) / 6f));
        return height;
    }

    private static float Flatten(float height, float x, float z, Vector2 center, float radius)
    {
        float d = Vector2.Distance(new Vector2(x, z), center);
        float t = Mathf.Clamp01((d - radius) / 6f);
        return Mathf.Lerp(DeskBase, height, t);
    }

    private static RulerBridge[] Bridges;

    private static void BuildZonesSection()
    {
        GameObject.FindAnyObjectByType<GameManager>().KillPlaneY = 3f;

        Material rulerMat = ColorMat("Ruler", new Color(0.93f, 0.86f, 0.55f), 0.5f);
        Material inkMat = ColorMat("RulerInk", new Color(0.1f, 0.1f, 0.12f), 0.2f);
        Bridges = new RulerBridge[RidgeZ.Length];
        for (int i = 0; i < RidgeZ.Length; i++)
        {
            Bridges[i] = BuildRulerBridge(i, RidgeZ[i], rulerMat, inkMat);
        }

        // Bake the NavMesh with the rulers lowered so the zones are linked, then raise them again;
        // a carving obstacle blocks each trench until its ruler actually lowers.
        foreach (RulerBridge bridge in Bridges)
        {
            bridge.transform.localRotation = Quaternion.identity;
        }
        RebakeNavMesh();
        foreach (RulerBridge bridge in Bridges)
        {
            bridge.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        }

        var zoneRoot = new GameObject("Zones").transform;
        ZoneObjects = new[]
        {
            BuildZone(zoneRoot, 1, "The Homework Margin", -125f, RidgeZ[0], ZoneCups[0], ZoneCaptains[0], Bridges[0], PlayerSpawn, false),
            BuildZone(zoneRoot, 2, "The Coffee-Stained Desk", RidgeZ[0], RidgeZ[1], ZoneCups[1], ZoneCaptains[1], Bridges[1],
                new Vector2(0f, RidgeZ[0] + 12f), false),
            BuildZone(zoneRoot, 3, "The Pencil Case", RidgeZ[1], 125f, ZoneCups[2], ZoneCaptains[2], null,
                new Vector2(0f, RidgeZ[1] + 12f), true),
        };
    }

    private static Zone[] ZoneObjects;

    private static RulerBridge BuildRulerBridge(int index, float ridgeZ, Material rulerMat, Material inkMat)
    {
        const float length = 13f;
        const float width = 6f;
        const float thickness = 0.5f;

        // The hinge sits on the near (south) lip of the trench.
        var hinge = new GameObject($"RulerBridge{index + 1}");
        hinge.transform.position = new Vector3(0f, DeskBase - 0.05f, ridgeZ - TrenchHalfLength - 0.5f);
        hinge.layer = GroundLayer;

        GameObject ruler = Prim(PrimitiveType.Cube, "Ruler", hinge.transform, new Vector3(0f, -thickness * 0.5f, length * 0.5f),
            new Vector3(width, thickness, length), rulerMat);
        ruler.layer = GroundLayer;
        for (int cm = 0; cm <= 12; cm++)
        {
            float tick = cm % 5 == 0 ? 1.2f : 0.6f;
            Prim(PrimitiveType.Cube, "Tick" + cm, ruler.transform,
                new Vector3(0.5f - tick / width * 0.5f, 0.51f, -0.5f + (cm + 0.5f) / 13.5f),
                new Vector3(tick / width, 0.02f, 0.012f), inkMat, false);
        }
        var kinematic = hinge.AddComponent<Rigidbody>();
        kinematic.isKinematic = true;

        var blockerGo = new GameObject("TrenchBlocker");
        blockerGo.transform.position = new Vector3(0f, DeskBase, ridgeZ);
        var blocker = blockerGo.AddComponent<NavMeshObstacle>();
        blocker.shape = NavMeshObstacleShape.Box;
        blocker.size = new Vector3(TrenchHalfWidth * 2f + 4f, 6f, TrenchHalfLength * 2f);
        blocker.carving = true;
        blocker.carveOnlyStationary = false;

        var bridge = hinge.AddComponent<RulerBridge>();
        SetSerialized(bridge, "blocker", blocker);
        return bridge;
    }

    private static Zone BuildZone(Transform parent, int number, string name, float minZ, float maxZ, PencilCup cup,
        PencilEnemy captain, RulerBridge exit, Vector2 checkpointXZ, bool final)
    {
        var go = new GameObject($"Zone{number}_{name.Replace(" ", "")}");
        go.transform.SetParent(parent, false);
        var checkpoint = new GameObject("Checkpoint").transform;
        checkpoint.SetParent(go.transform, false);
        checkpoint.position = GroundPoint(checkpointXZ.x, checkpointXZ.y, 1f);

        var zone = go.AddComponent<Zone>();
        SetSerialized(zone, "number", number);
        SetSerialized(zone, "zoneName", name);
        SetSerialized(zone, "minZ", minZ);
        SetSerialized(zone, "maxZ", maxZ);
        SetSerialized(zone, "spawner", cup);
        SetSerialized(zone, "captain", captain);
        SetSerialized(zone, "exitBridge", exit);
        SetSerialized(zone, "checkpoint", checkpoint);
        SetSerialized(zone, "isFinalZone", final);
        return zone;
    }
}
