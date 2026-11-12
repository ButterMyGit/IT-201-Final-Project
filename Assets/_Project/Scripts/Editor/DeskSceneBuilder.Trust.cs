using UnityEngine;

/// <summary>Feature 15: Highlighter trust (camp, rammable twins, pencil markers).</summary>
public static partial class DeskSceneBuilder
{
    private static void BuildTrustSection()
    {
        Material glow = ColorMat("HighlightMarker", new Color(1f, 0.95f, 0.1f), 0.9f);
        glow.EnableKeyword("_EMISSION");
        glow.SetColor("_EmissionColor", new Color(1f, 0.9f, 0.1f) * 2f);
        glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

        var marker = new GameObject("PencilMarker");
        Prim(PrimitiveType.Cube, "Diamond", marker.transform, Vector3.zero, new Vector3(0.8f, 0.8f, 0.8f), glow, false, new Vector3(45f, 0f, 45f));
        Prim(PrimitiveType.Cylinder, "Stem", marker.transform, new Vector3(0f, -1.1f, 0f), new Vector3(0.12f, 0.6f, 0.12f), glow, false);
        SetLayerRecursively(marker, 2);
        GameObject markerPrefab = SavePrefab(marker, "PencilMarker");

        GameObject twins = HighlighterTwinsNpc.gameObject;
        var rb = twins.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        var camp = twins.AddComponent<HighlighterCamp>();
        SetSerialized(camp, "markerPrefab", markerPrefab);
        foreach (Collider body in twins.GetComponentsInChildren<Collider>())
        {
            var highlighter = body.gameObject.AddComponent<Highlighter>();
            SetSerialized(highlighter, "camp", camp);
        }
    }
}
