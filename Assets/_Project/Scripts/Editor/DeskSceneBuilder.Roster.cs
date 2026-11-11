using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Feature 8 (Progression, core): escalating enemy roster. Jabbers in zone 1, Colored Pencils
/// (and later Stabbers) in zone 2, then General Click; each zone has a pencil-cup spawner and
/// a captain. Also bakes the NavMesh the pencils walk on.
/// </summary>
public static partial class DeskSceneBuilder
{
    private static int PencilLayer;
    private static GameObject JabberPrefab;
    private static GameObject CaptainPrefab;
    private static GameObject GeneralClickPrefab;
    private static GameObject[] ColoredPencilPrefabs;
    private static GameObject PencilCupPrefab;

    private static void BuildRosterSection()
    {
        PencilLayer = EnsureLayer("Pencil");

        JabberPrefab = BuildPencilEnemyPrefab("Jabber", PencilEnemy.Kind.Jabber, PencilMaterial, 100f, 1f, GraphiteMaterial,
            configure: root => AddJabberAI(root, 3f, 5.5f, 0.6f));

        var colors = new (string name, Color tint)[]
        {
            ("Red", new Color(1f, 0.35f, 0.35f)),
            ("Blue", new Color(0.4f, 0.55f, 1f)),
            ("Green", new Color(0.45f, 1f, 0.45f)),
        };
        ColoredPencilPrefabs = new GameObject[colors.Length];
        for (int i = 0; i < colors.Length; i++)
        {
            Material tinted = MakeLit(Root + $"/Materials/ColoredPencil{colors[i].name}.mat", colors[i].tint,
                Tex(TexRoot + "/Pencil/Pencil_albedo.jpeg"), Tex(TexRoot + "/Pencil/Pencil_normal.png"), 0.45f);
            ColoredPencilPrefabs[i] = BuildPencilEnemyPrefab("ColoredPencil" + colors[i].name, PencilEnemy.Kind.Colored, tinted,
                80f, 0.9f, GraphiteMaterial, configure: root => AddJabberAI(root, 4.5f, 7.5f, 0.45f));
        }

        Material captainMat = MakeLit(Root + "/Materials/CaptainPencil.mat", new Color(1f, 0.85f, 0.45f),
            Tex(TexRoot + "/Pencil/Pencil_albedo.jpeg"), Tex(TexRoot + "/Pencil/Pencil_normal.png"), 0.6f);
        CaptainPrefab = BuildPencilEnemyPrefab("CaptainPencil", PencilEnemy.Kind.Captain, captainMat, 200f, 1.5f, GraphiteMaterial,
            snapThreshold: 55f, configure: root =>
            {
                AddJabberAI(root, 2.5f, 5f, 0.8f);
                AddCaptainHat(root);
            });

        Material clickMat = MakeLit(Root + "/Materials/GeneralClick.mat", new Color(0.25f, 0.3f, 0.55f), null, null, 0.85f);
        GeneralClickPrefab = BuildPencilEnemyPrefab("GeneralClick", PencilEnemy.Kind.GeneralClick, clickMat, 300f, 2.2f,
            GraphiteMaterial, snapThreshold: 65f, enemyType: typeof(GeneralClick), configure: root =>
            {
                AddJabberAI(root, 2f, 4.5f, 0.9f);
                AddCaptainHat(root);
                // The "click" button on the back end of the mechanical pencil.
                Transform body = root.transform.Find("Body");
                Prim(PrimitiveType.Cylinder, "ClickButton", body, new Vector3(0f, 0f, -GetPencilInfo().Length * 0.5f - 0.25f),
                    new Vector3(0.35f, 0.25f, 0.35f), ColorMat("ClickChrome", new Color(0.85f, 0.85f, 0.9f), 0.95f), false,
                    new Vector3(90f, 0f, 0f));
                var boss = root.GetComponent<GeneralClick>();
                SetSerialized(boss, "minionPrefab", JabberPrefab);
            });

        StabberPrefab = BuildStabberPrefab();
        PencilCupPrefab = BuildPencilCupPrefab();
        AddScribblersToRoster();
        BakeNavMesh();
        PlaceRoster();
    }

    private static void AddJabberAI(GameObject root, float patrolSpeed, float chaseSpeed, float windUp)
    {
        var agent = root.AddComponent<NavMeshAgent>();
        agent.radius = 0.8f;
        agent.height = 1.5f;
        agent.baseOffset = 0f;
        agent.acceleration = 20f;
        agent.angularSpeed = 0f;
        agent.stoppingDistance = 0.5f;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
        var ai = root.AddComponent<JabberAI>();
        SetSerialized(ai, "patrolSpeed", patrolSpeed);
        SetSerialized(ai, "chaseSpeed", chaseSpeed);
        SetSerialized(ai, "windUpTime", windUp);
    }

    private static void AddCaptainHat(GameObject root)
    {
        Transform body = root.transform.Find("Body");
        Material red = ColorMat("CaptainSash", new Color(0.8f, 0.1f, 0.15f), 0.4f);
        Prim(PrimitiveType.Cylinder, "Sash", body, Vector3.zero, new Vector3(0.62f, 0.12f, 0.62f), red, false, new Vector3(90f, 0f, 0f));
    }

    private static GameObject BuildPencilCupPrefab()
    {
        Material cupMat = ColorMat("PencilCup", new Color(0.15f, 0.35f, 0.3f), 0.55f);
        var cup = new GameObject("PencilCup");
        var visuals = new GameObject("Visuals").transform;
        visuals.SetParent(cup.transform, false);
        Prim(PrimitiveType.Cylinder, "Cup", visuals, new Vector3(0f, 2f, 0f), new Vector3(4f, 2f, 4f), cupMat, false);
        Prim(PrimitiveType.Cylinder, "Rim", visuals, new Vector3(0f, 4f, 0f), new Vector3(4.3f, 0.12f, 4.3f), cupMat, false);
        for (int i = 0; i < 5; i++)
        {
            var holder = new GameObject("DecorPencil" + i).transform;
            holder.SetParent(visuals, false);
            float angle = i * 72f;
            holder.localPosition = Quaternion.Euler(0f, angle, 0f) * new Vector3(0.9f, 4.5f, 0f);
            holder.localRotation = Quaternion.Euler(-80f + i * 4f, angle, 0f);
            AttachPencilModel(holder, PencilMaterial);
        }
        var collider = cup.AddComponent<CapsuleCollider>();
        collider.radius = 2f;
        collider.height = 4.2f;
        collider.center = new Vector3(0f, 2.1f, 0f);
        var spawn = new GameObject("SpawnPoint").transform;
        spawn.SetParent(cup.transform, false);
        spawn.localPosition = new Vector3(0f, 0f, 4f);

        var modifier = cup.AddComponent<NavMeshModifier>();
        modifier.overrideArea = true;
        modifier.area = 1; // Not Walkable: pencils never spawn or walk on top of the cup
        var spawner = cup.AddComponent<PencilCup>();
        SetSerialized(spawner, "spawnPoint", spawn);
        SetSerialized(spawner, "visuals", visuals);
        return SavePrefab(cup, "PencilCup");
    }

    private static void PlaceRoster()
    {
        ZoneCups = new[]
        {
            PlaceCup(Zone1Cup, new Object[] { JabberPrefab }, 4),
            PlaceCup(Zone2Cup, Zone2Roster(), 5),
            PlaceCup(Zone3Cup, new Object[] { JabberPrefab, ColoredPencilPrefabs[0], ColoredPencilPrefabs[2], StabberPrefab }, 5),
        };
        ZoneCaptains = new[]
        {
            PlacePrefab(CaptainPrefab, Zone1Captain, 180f).GetComponent<PencilEnemy>(),
            PlacePrefab(CaptainPrefab, Zone2Captain, 180f).GetComponent<PencilEnemy>(),
            PlacePrefab(GeneralClickPrefab, GeneralClickSpot, 180f).GetComponent<PencilEnemy>(),
        };
    }

    private static PencilCup[] ZoneCups;
    private static PencilEnemy[] ZoneCaptains;

    /// <summary>Zone 2 escalates to Colored Pencils (and Stabbers once Feature 5 exists).</summary>
    private static Object[] Zone2Roster()
    {
        var roster = new System.Collections.Generic.List<Object> { JabberPrefab };
        roster.AddRange(ColoredPencilPrefabs);
        if (StabberPrefab != null)
        {
            roster.Add(StabberPrefab);
            roster.Add(StabberPrefab);
        }
        return roster.ToArray();
    }

    private static GameObject StabberPrefab;

    private static PencilCup PlaceCup(Vector2 xz, Object[] spawns, int maxAlive)
    {
        GameObject cup = PlacePrefab(PencilCupPrefab, xz, 0f);
        var spawner = cup.GetComponent<PencilCup>();
        SetSerializedArray(spawner, "spawnPrefabs", spawns);
        SetSerialized(spawner, "maxAlive", maxAlive);
        return spawner;
    }

    private static GameObject PlacePrefab(GameObject prefab, Vector2 xz, float yaw)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.SetPositionAndRotation(GroundPoint(xz.x, xz.y), Quaternion.Euler(0f, yaw, 0f));
        return instance;
    }

    private static NavMeshSurface NavSurface;

    private static void BakeNavMesh()
    {
        var nav = new GameObject("Navigation");
        NavSurface = nav.AddComponent<NavMeshSurface>();
        NavSurface.collectObjects = CollectObjects.All;
        NavSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        NavSurface.layerMask = (1 << GroundLayer) | 1; // Ground + Default (drawers, cups, walls)
        NavSurface.overrideTileSize = false;
        RebakeNavMesh();
    }

    private static void RebakeNavMesh()
    {
        NavSurface.BuildNavMesh();
        const string path = Root + "/Settings/DeskNavMesh.asset";
        if (AssetDatabase.LoadAssetAtPath<NavMeshData>(path) != null)
        {
            AssetDatabase.DeleteAsset(path);
        }
        AssetDatabase.CreateAsset(NavSurface.navMeshData, path);
        EditorUtility.SetDirty(NavSurface);
    }
}
