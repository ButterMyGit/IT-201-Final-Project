using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Feature 12: graphite patch prefab and scribbling pencils.</summary>
public static partial class DeskSceneBuilder
{
    private static GameObject GraphitePatchPrefab;

    private static GameObject BuildGraphitePatchPrefab()
    {
        Material graphite = ColorMat("GraphitePatch", new Color(0.15f, 0.15f, 0.17f), 0.85f);
        var patch = new GameObject("GraphitePatch");
        patch.layer = 2; // Ignore Raycast
        GameObject visual = Prim(PrimitiveType.Cylinder, "Scribble", patch.transform, Vector3.zero, new Vector3(2.6f, 0.015f, 1.8f), graphite, false);
        visual.layer = 2;
        // A few overlapping strokes so it reads as a scribble, not a disc.
        for (int i = 0; i < 3; i++)
        {
            GameObject stroke = Prim(PrimitiveType.Cube, "Stroke" + i, patch.transform, new Vector3((i - 1) * 0.5f, 0.02f, (i - 1) * 0.3f),
                new Vector3(2.4f - i * 0.4f, 0.01f, 0.18f), graphite, false, new Vector3(0f, 25f + i * 50f, 0f));
            stroke.layer = 2;
        }
        var trigger = patch.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(2.6f, 1.6f, 2.2f);
        trigger.center = new Vector3(0f, 0.7f, 0f);
        var component = patch.AddComponent<GraphitePatch>();
        SetSerialized(component, "visual", visual.GetComponent<Renderer>());
        return SavePrefab(patch, "GraphitePatch");
    }

    /// <summary>Adds scribbling to every ground pencil prefab (Jabbers, Colored, Captains, General Click).</summary>
    private static void AddScribblersToRoster()
    {
        GraphitePatchPrefab = BuildGraphitePatchPrefab();
        var targets = new List<(GameObject prefab, Color color, float interval)>
        {
            (JabberPrefab, new Color(0.15f, 0.15f, 0.17f), 7f),
            (CaptainPrefab, new Color(0.15f, 0.15f, 0.17f), 9f),
            (GeneralClickPrefab, new Color(0.1f, 0.1f, 0.25f), 6f),
            (ColoredPencilPrefabs[0], new Color(0.75f, 0.15f, 0.15f), 6f),
            (ColoredPencilPrefabs[1], new Color(0.15f, 0.25f, 0.8f), 6f),
            (ColoredPencilPrefabs[2], new Color(0.15f, 0.6f, 0.2f), 6f),
        };
        foreach (var (prefab, color, interval) in targets)
        {
            string path = AssetDatabase.GetAssetPath(prefab);
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            if (!contents.TryGetComponent(out PencilScribbler scribbler))
            {
                scribbler = contents.AddComponent<PencilScribbler>();
            }
            SetSerialized(scribbler, "patchPrefab", GraphitePatchPrefab.GetComponent<GraphitePatch>());
            SetSerialized(scribbler, "scribbleColor", color);
            SetSerialized(scribbler, "baseInterval", interval);
            PrefabUtility.SaveAsPrefabAsset(contents, path);
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }
}
