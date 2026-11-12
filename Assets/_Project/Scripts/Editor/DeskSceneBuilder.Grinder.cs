using UnityEditor;
using UnityEngine;

/// <summary>Feature 11: Grinder the pocket sharpener and the Shavings it produces.</summary>
public static partial class DeskSceneBuilder
{
    private const string SharpenerModelPath = Root + "/Art/Models/Sharpener/PencilSharpener.fbx";

    private static void BuildGrinderSection()
    {
        FitModelScale(SharpenerModelPath, 1.1f);
        Material sharpener = ColorMat("Grinder", new Color(0.25f, 0.5f, 0.9f), 0.8f);
        Material woodCurl = ColorMat("Shaving", new Color(0.9f, 0.75f, 0.5f), 0.2f);

        var curl = new GameObject("Shaving");
        Prim(PrimitiveType.Cylinder, "Curl", curl.transform, Vector3.zero, new Vector3(0.18f, 0.02f, 0.18f), woodCurl, false);
        var curlCollider = curl.AddComponent<BoxCollider>();
        curlCollider.size = new Vector3(0.18f, 0.04f, 0.18f);
        var curlBody = curl.AddComponent<Rigidbody>();
        curlBody.mass = 0.01f;
        SetLayerRecursively(curl, 2);
        GameObject shavingPrefab = SavePrefab(curl, "Shaving");

        var grinder = new GameObject("Grinder");
        grinder.transform.position = PlayerObject.transform.position + new Vector3(1.4f, 1.6f, -1.2f);
        var pivot = new GameObject("Model").transform;
        pivot.SetParent(grinder.transform, false);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SharpenerModelPath));
        model.transform.SetParent(pivot, false);
        AssignMaterial(model, sharpener);
        Bounds b = RendererBounds(model);
        model.transform.position -= b.center - pivot.position;
        // Eyes so Grinder reads as a pet.
        Material white = ColorMat("EyeWhite", Color.white, 0.6f);
        Material black = ColorMat("EyePupil", Color.black, 0.6f);
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject eye = Prim(PrimitiveType.Sphere, "Eye", grinder.transform, new Vector3(side * 0.18f, 0.3f, 0.4f), Vector3.one * 0.2f, white, false);
            Prim(PrimitiveType.Sphere, "Pupil", eye.transform, new Vector3(0f, 0f, 0.35f), Vector3.one * 0.5f, black, false);
        }

        var pet = grinder.AddComponent<GrinderPet>();
        SetSerialized(pet, "model", pivot);
        SetSerialized(pet, "shavingPrefab", shavingPrefab);
        SetLayerRecursively(grinder, 2);
        SavePrefab(Object.Instantiate(grinder), "Grinder");
    }
}
