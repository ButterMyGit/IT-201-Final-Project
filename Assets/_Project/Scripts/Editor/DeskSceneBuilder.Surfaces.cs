using UnityEditor;
using UnityEngine;

/// <summary>Feature 3: slick graphite spills and glue puddles on the Coffee-Stained Desk (zone 2).</summary>
public static partial class DeskSceneBuilder
{
    private static readonly Vector3[] GluePuddles =
    {
        new Vector3(-14f, -12f, 7f),
        new Vector3(18f, -22f, 6f),
        new Vector3(-42f, 18f, 8f),
        new Vector3(8f, 24f, 5f),
    };

    private static readonly Vector3[] GraphiteSlicks =
    {
        new Vector3(-30f, -30f, 9f),
        new Vector3(26f, 20f, 8f),
        new Vector3(55f, 2f, 7f),
        new Vector3(-8f, 2f, 6f),
    };

    private static readonly Vector3[] CoffeeStains =
    {
        new Vector3(-55f, -30f, 11f),
        new Vector3(40f, -8f, 9f),
        new Vector3(-20f, 25f, 7f),
    };

    private static PhysicsMaterial NormalGrip;

    private static void BuildSurfacesSection()
    {
        NormalGrip = PlayerObject.GetComponent<BoxCollider>().sharedMaterial;
        PhysicsMaterial slick = PhysicsMat("GraphiteSlick", 0f, 0f, PhysicsMaterialCombine.Minimum);
        PhysicsMaterial glue = PhysicsMat("Glue", 1.2f, 1.5f, PhysicsMaterialCombine.Maximum);

        var response = PlayerObject.AddComponent<SurfaceResponse>();
        SetSerialized(response, "normalMaterial", NormalGrip);
        SetSerialized(response, "slickMaterial", slick);
        SetSerialized(response, "glueMaterial", glue);

        var root = new GameObject("Surfaces").transform;
        Material glueMat = TransparentMat("GluePuddle", new Color(0.95f, 0.95f, 0.85f, 0.75f));
        Material slickMat = ColorMat("GraphiteSpill", new Color(0.12f, 0.12f, 0.14f), 0.95f);
        Material coffeeMat = TransparentMat("CoffeeStain", new Color(0.35f, 0.2f, 0.08f, 0.45f));

        foreach (Vector3 p in GluePuddles)
        {
            SurfacePatch(root, "GluePuddle", p, glueMat, SurfaceKind.Glue, 0.05f);
        }
        foreach (Vector3 p in GraphiteSlicks)
        {
            SurfacePatch(root, "GraphiteSlick", p, slickMat, SurfaceKind.Graphite, 0.03f);
        }
        foreach (Vector3 p in CoffeeStains)
        {
            // Decorative rings that give zone 2 its name.
            Vector3 pos = GroundPoint(p.x, p.y, 0.02f);
            GameObject ring = Prim(PrimitiveType.Cylinder, "CoffeeStain", root, pos, new Vector3(p.z * 2f, 0.01f, p.z * 2f), coffeeMat, false);
            ring.layer = 2;
        }
    }

    private static void SurfacePatch(Transform parent, string name, Vector3 xzRadius, Material material, SurfaceKind kind, float lift)
    {
        Vector3 pos = GroundPoint(xzRadius.x, xzRadius.y, lift);
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.layer = 2;
        float d = xzRadius.z * 2f;
        GameObject visual = Prim(PrimitiveType.Cylinder, "Visual", go.transform, Vector3.zero, new Vector3(d, 0.02f, d * 0.75f), material, false,
            new Vector3(0f, Random.Range(0f, 180f), 0f));
        visual.layer = 2;
        var trigger = go.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(d * 0.8f, 2f, d * 0.8f);
        trigger.center = new Vector3(0f, 0.8f, 0f);
        var zone = go.AddComponent<SurfaceZone>();
        SetSerialized(zone, "kind", kind);
    }

    private static PhysicsMaterial PhysicsMat(string name, float dynamic, float stat, PhysicsMaterialCombine combine)
    {
        string path = Root + "/Settings/" + name + ".physicMaterial";
        var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
        if (material == null)
        {
            material = new PhysicsMaterial(name);
            AssetDatabase.CreateAsset(material, path);
        }
        material.dynamicFriction = dynamic;
        material.staticFriction = stat;
        material.frictionCombine = combine;
        material.bounciness = 0f;
        EditorUtility.SetDirty(material);
        return material;
    }
}
