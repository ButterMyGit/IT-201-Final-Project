using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Feature 2: Tumble Dash + ram damage on the player, and the pencil base prefab with snapping.</summary>
public static partial class DeskSceneBuilder
{
    private struct PencilModelInfo
    {
        public Quaternion TipToForward; // rotates the model so its tip points along +Z
        public Vector3 CenterAfterRotation;
        public float Length;
        public float Radius;
    }

    private static PencilModelInfo? cachedPencilInfo;
    private static GameObject BrokenPencilPrefab;
    private static GameObject TipDebrisPrefab;
    private static GameObject JabberPrefab;

    private static void BuildCombatSection()
    {
        cachedPencilInfo = null;
        PlayerObject.AddComponent<TumbleDash>();
        PlayerObject.AddComponent<EraserCombat>();

        // Crumb Shot crumbs deal damage.
        string crumbPath = Root + "/Prefabs/RubberCrumb.prefab";
        GameObject crumbContents = PrefabUtility.LoadPrefabContents(crumbPath);
        if (crumbContents.GetComponent<Crumb>() == null)
        {
            crumbContents.AddComponent<Crumb>();
        }
        PrefabUtility.SaveAsPrefabAsset(crumbContents, crumbPath);
        PrefabUtility.UnloadPrefabContents(crumbContents);

        Material graphite = ColorMat("Graphite", new Color(0.18f, 0.18f, 0.2f), 0.6f);

        // Snapped graphite tip that flies off.
        var debris = new GameObject("TipDebris");
        Prim(PrimitiveType.Capsule, "Lead", debris.transform, Vector3.zero, new Vector3(0.12f, 0.25f, 0.12f), graphite, false, new Vector3(90f, 0f, 0f));
        var debrisCollider = debris.AddComponent<CapsuleCollider>();
        debrisCollider.radius = 0.08f;
        debrisCollider.height = 0.5f;
        debrisCollider.direction = 2;
        var debrisBody = debris.AddComponent<Rigidbody>();
        debrisBody.mass = 0.05f;
        TipDebrisPrefab = SavePrefab(debris, "TipDebris");

        // Two-half broken pencil.
        var broken = new GameObject("BrokenPencil");
        PencilModelInfo info = GetPencilInfo();
        for (int i = 0; i < 2; i++)
        {
            var half = new GameObject(i == 0 ? "FrontHalf" : "BackHalf");
            half.transform.SetParent(broken.transform, false);
            half.transform.localPosition = new Vector3(0f, 0f, (i == 0 ? 1f : -1f) * info.Length * 0.26f);
            GameObject model = AttachPencilModel(half.transform, PencilMaterial);
            model.transform.localScale = new Vector3(1f, 1f, 0.5f);
            model.transform.localPosition = Vector3.Scale(model.transform.localPosition, new Vector3(1f, 1f, 0.5f));
            var capsule = half.AddComponent<CapsuleCollider>();
            capsule.direction = 2;
            capsule.radius = info.Radius;
            capsule.height = info.Length * 0.5f;
            var rb = half.AddComponent<Rigidbody>();
            rb.mass = 0.2f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            half.AddComponent<BrokenPencilHalf>();
        }
        BrokenPencilPrefab = SavePrefab(broken, "BrokenPencil");

        JabberPrefab = BuildPencilEnemyPrefab("Jabber", PencilEnemy.Kind.Jabber, PencilMaterial, 100f, 1f, graphite);
        PlaceTestPencils();
    }

    /// <summary>
    /// Root (kinematic Rigidbody) → Body (hovering, collider, scaled for length) → pencil model + lead tip.
    /// The tip points along the root's +Z.
    /// </summary>
    private static GameObject BuildPencilEnemyPrefab(string name, PencilEnemy.Kind kind, Material material, float length,
        float scale, Material graphite)
    {
        PencilModelInfo info = GetPencilInfo();
        var root = new GameObject(name);
        var rootBody = root.AddComponent<Rigidbody>();
        rootBody.isKinematic = true;
        rootBody.interpolation = RigidbodyInterpolation.Interpolate;

        var body = new GameObject("Body");
        body.transform.SetParent(root.transform, false);
        body.transform.localScale = Vector3.one * scale;
        AttachPencilModel(body.transform, material);
        var capsule = body.AddComponent<CapsuleCollider>();
        capsule.direction = 2;
        capsule.radius = info.Radius * 1.3f;
        capsule.height = info.Length;

        GameObject lead = Prim(PrimitiveType.Capsule, "Lead", body.transform, new Vector3(0f, 0f, info.Length * 0.5f + 0.05f),
            new Vector3(0.1f, 0.18f, 0.1f), graphite, false, new Vector3(90f, 0f, 0f));
        var tipPoint = new GameObject("TipPoint").transform;
        tipPoint.SetParent(body.transform, false);
        tipPoint.localPosition = new Vector3(0f, 0f, info.Length * 0.5f + 0.15f);

        var hover = root.AddComponent<PencilHover>();
        SetSerialized(hover, "body", body.transform);
        SetSerialized(hover, "hoverHeight", 0.45f * scale + 0.25f);
        SetSerialized(hover, "bobAmplitude", 0.12f * scale);

        var enemy = root.AddComponent<PencilEnemy>();
        SetSerialized(enemy, "kind", kind);
        SetSerialized(enemy, "maxLength", length);
        SetSerialized(enemy, "body", body.transform);
        SetSerialized(enemy, "tipPiece", lead);
        SetSerialized(enemy, "tipPoint", tipPoint);
        SetSerialized(enemy, "brokenPrefab", BrokenPencilPrefab);
        SetSerialized(enemy, "tipDebrisPrefab", TipDebrisPrefab);
        SetSerialized(enemy, "capEraserPrefab", CapEraserPrefab.GetComponent<RubberPickup>());
        return SavePrefab(root, name);
    }

    private static void PlaceTestPencils()
    {
        foreach (Vector3 spot in TestPencilSpots())
        {
            var pencil = (GameObject)PrefabUtility.InstantiatePrefab(JabberPrefab);
            pencil.transform.position = GroundPoint(spot.x, spot.z);
            pencil.transform.rotation = Quaternion.Euler(0f, spot.y, 0f);
        }
    }

    /// <summary>Pencil model under <paramref name="parent"/>, tip along +Z, centered on the parent.</summary>
    private static GameObject AttachPencilModel(Transform parent, Material material)
    {
        PencilModelInfo info = GetPencilInfo();
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PencilModelPath));
        model.name = "PencilModel";
        model.transform.SetParent(parent, false);
        model.transform.localRotation = info.TipToForward;
        model.transform.localPosition = -info.CenterAfterRotation;
        AssignMaterial(model, material);
        return model;
    }

    private static PencilModelInfo GetPencilInfo()
    {
        if (cachedPencilInfo.HasValue)
        {
            return cachedPencilInfo.Value;
        }

        var temp = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PencilModelPath));
        temp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        List<Vector3> points = CollectVertices(temp);
        Bounds bounds = RendererBounds(temp);
        int longAxis = LongestAxis(bounds.size);
        float min = bounds.min[longAxis];
        float max = bounds.max[longAxis];
        float slice = (max - min) * 0.04f;
        float radiusAtMin = 0f, radiusAtMax = 0f, maxRadius = 0f;
        foreach (Vector3 p in points)
        {
            Vector3 offset = p - bounds.center;
            offset[longAxis] = 0f;
            float radius = offset.magnitude;
            maxRadius = Mathf.Max(maxRadius, radius);
            if (p[longAxis] <= min + slice) radiusAtMin = Mathf.Max(radiusAtMin, radius);
            if (p[longAxis] >= max - slice) radiusAtMax = Mathf.Max(radiusAtMax, radius);
        }
        Object.DestroyImmediate(temp);

        bool tipAtMax = radiusAtMax < radiusAtMin;
        Vector3 tipDirection = Axis(longAxis) * (tipAtMax ? 1f : -1f);
        Quaternion rotation = Quaternion.FromToRotation(tipDirection, Vector3.forward);
        cachedPencilInfo = new PencilModelInfo
        {
            TipToForward = rotation,
            CenterAfterRotation = rotation * bounds.center,
            Length = max - min,
            Radius = Mathf.Max(0.05f, maxRadius),
        };
        return cachedPencilInfo.Value;
    }
}
