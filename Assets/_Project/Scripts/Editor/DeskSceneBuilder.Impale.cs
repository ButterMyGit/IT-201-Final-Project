using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

/// <summary>Feature 5: Stabber prefab (charcoal pencils that dive) and the shadow warning marker.</summary>
public static partial class DeskSceneBuilder
{
    private static GameObject BuildStabberPrefab()
    {
        GameObject marker = BuildShadowMarkerPrefab();
        Material charcoal = MakeLit(Root + "/Materials/StabberPencil.mat", new Color(0.55f, 0.5f, 0.75f),
            Tex(TexRoot + "/Pencil/Pencil_albedo.jpeg"), Tex(TexRoot + "/Pencil/Pencil_normal.png"), 0.5f);

        return BuildPencilEnemyPrefab("Stabber", PencilEnemy.Kind.Stabber, charcoal, 60f, 0.85f, GraphiteMaterial, configure: root =>
        {
            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.8f;
            agent.height = 1.5f;
            agent.acceleration = 25f;
            agent.angularSpeed = 0f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            var ai = root.AddComponent<StabberAI>();
            SetSerialized(ai, "shadowMarkerPrefab", marker);
        });
    }

    private static GameObject BuildShadowMarkerPrefab()
    {
        Material shadow = TransparentMat("StabberShadow", new Color(0.05f, 0f, 0.1f, 0.55f));
        var marker = new GameObject("ShadowMarker");
        Prim(PrimitiveType.Cylinder, "Shadow", marker.transform, Vector3.zero, new Vector3(1f, 0.01f, 1f), shadow, false);
        Prim(PrimitiveType.Cylinder, "Ring", marker.transform, new Vector3(0f, 0.005f, 0f), new Vector3(1.25f, 0.005f, 1.25f),
            TransparentMat("StabberShadowRing", new Color(1f, 0.15f, 0.15f, 0.45f)), false);
        return SavePrefab(marker, "ShadowMarker");
    }

    /// <summary>A URP/Lit material set up for alpha-blended transparency.</summary>
    private static Material TransparentMat(string name, Color color)
    {
        Material material = ColorMat(name, color, 0.1f);
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)RenderQueue.Transparent;
        material.SetShaderPassEnabled("DepthOnly", false);
        material.SetShaderPassEnabled("ShadowCaster", false);
        UnityEditor.EditorUtility.SetDirty(material);
        return material;
    }
}
