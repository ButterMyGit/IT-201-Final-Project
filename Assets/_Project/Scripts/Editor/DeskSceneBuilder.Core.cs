using UnityEngine;

/// <summary>Core game objects and Feature 10 (Rubber): GameManager, HUD, pickups, Supply Drawers.</summary>
public static partial class DeskSceneBuilder
{
    private static GameObject CapEraserPrefab;
    private static GameObject RubberBitPrefab;
    private static GameObject SupplyDrawerPrefab;

    private static void BuildCoreSection()
    {
        new GameObject("GameManager").AddComponent<GameManager>();

        GameObject hud = GameObject.Find("HUD");
        hud.AddComponent<HUD>();

        PlayerObject.AddComponent<EraserRubber>();

        Material pink = ColorMat("CapEraser", new Color(1f, 0.5f, 0.65f), 0.2f);
        Material metal = ColorMat("Ferrule", new Color(0.78f, 0.75f, 0.6f), 0.8f);
        Material wood = MakeLit(Root + "/Materials/DrawerWood.mat", new Color(0.85f, 0.7f, 0.55f),
            Tex(TexRoot + "/Wood/Wood049_1K-JPG_Color.jpg"), Tex(TexRoot + "/Wood/Wood049_1K-JPG_NormalGL.jpg"), 0.25f);
        Material brass = ColorMat("Brass", new Color(0.85f, 0.7f, 0.3f), 0.85f);

        // Pencil cap eraser (+15): pink cylinder with a metal ferrule ring.
        var cap = new GameObject("CapEraser");
        Prim(PrimitiveType.Cylinder, "Rubber", cap.transform, new Vector3(0f, 0.15f, 0f), new Vector3(0.35f, 0.15f, 0.35f), pink, false);
        Prim(PrimitiveType.Cylinder, "Ferrule", cap.transform, new Vector3(0f, -0.1f, 0f), new Vector3(0.37f, 0.12f, 0.37f), metal, false);
        var capTrigger = cap.AddComponent<SphereCollider>();
        capTrigger.radius = 0.8f;
        capTrigger.isTrigger = true;
        RubberPickup capPickup = cap.AddComponent<RubberPickup>();
        SetSerialized(capPickup, "amount", 15f);
        SetSerialized(capPickup, "label", "Cap eraser");
        SetSerialized(capPickup, "lifetime", 30f);
        CapEraserPrefab = SavePrefab(cap, "CapEraser");

        // Rubber bit (+10): a small pink chunk handed out by Supply Drawers.
        var bit = new GameObject("RubberBit");
        Prim(PrimitiveType.Cube, "Chunk", bit.transform, Vector3.zero, new Vector3(0.45f, 0.3f, 0.3f), pink, false, new Vector3(15f, 30f, 10f));
        var bitTrigger = bit.AddComponent<SphereCollider>();
        bitTrigger.radius = 0.8f;
        bitTrigger.isTrigger = true;
        RubberPickup bitPickup = bit.AddComponent<RubberPickup>();
        SetSerialized(bitPickup, "amount", 10f);
        SetSerialized(bitPickup, "label", "Rubber bit");
        RubberBitPrefab = SavePrefab(bit, "RubberBit");

        // Supply Drawer: a little wooden drawer unit with a brass knob; the bit floats above it.
        var drawer = new GameObject("SupplyDrawer");
        Prim(PrimitiveType.Cube, "Cabinet", drawer.transform, new Vector3(0f, 0.6f, 0f), new Vector3(2.4f, 1.2f, 1.8f), wood);
        Prim(PrimitiveType.Cube, "DrawerFront", drawer.transform, new Vector3(0f, 0.6f, -0.92f), new Vector3(2.1f, 0.9f, 0.08f), wood, false);
        Prim(PrimitiveType.Sphere, "Knob", drawer.transform, new Vector3(0f, 0.6f, -1f), Vector3.one * 0.2f, brass, false);
        var spawnPoint = new GameObject("BitSpawn").transform;
        spawnPoint.SetParent(drawer.transform, false);
        spawnPoint.localPosition = new Vector3(0f, 1.9f, 0f);
        SupplyDrawer supply = drawer.AddComponent<SupplyDrawer>();
        SetSerialized(supply, "rubberBitPrefab", RubberBitPrefab.GetComponent<RubberPickup>());
        SetSerialized(supply, "spawnPoint", spawnPoint);
        SupplyDrawerPrefab = SavePrefab(drawer, "SupplyDrawer");

        PlaceSupplyDrawers();
    }

    /// <summary>Overridden by the zones section once the desk is laid out in zones.</summary>
    private static void PlaceSupplyDrawers()
    {
        foreach (Vector2 xz in SupplyDrawerSpots())
        {
            var instance = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(SupplyDrawerPrefab);
            instance.transform.position = GroundPoint(xz.x, xz.y);
            instance.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        }
    }
}
