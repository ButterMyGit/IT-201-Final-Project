using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Feature 14: erasers pinned to the desk with pushpins, waiting to be rescued.</summary>
public static partial class DeskSceneBuilder
{
    private static readonly (string name, Color tint, Vector2 xz)[] PinnedAllies =
    {
        ("Kneady", new Color(0.65f, 0.65f, 0.7f), new Vector2(-32f, -80f)),
        ("Gummy", new Color(0.45f, 0.65f, 1f), new Vector2(42f, -34f)),
        ("Vinny", new Color(0.95f, 0.95f, 0.95f), new Vector2(-22f, 22f)),
        ("Pinky", new Color(1f, 0.6f, 0.8f), new Vector2(-24f, 72f)),
    };

    private static void BuildAlliesSection()
    {
        int allyLayer = EnsureLayer("Ally");
        Material pinHead = ColorMat("PushPinHead", new Color(0.9f, 0.1f, 0.15f), 0.75f);
        Material pinNeedle = ColorMat("PushPinNeedle", new Color(0.8f, 0.8f, 0.85f), 0.95f);
        Bounds eraserBounds = MeasureModel(EraserModelPath);

        var root = new GameObject("PinnedAllies").transform;
        foreach (var (allyName, tint, xz) in PinnedAllies)
        {
            Material mat = MakeLit(Root + $"/Materials/Ally{allyName}.mat", tint,
                Tex(TexRoot + "/Eraser/eraser1_Base_color.jpg"), Tex(TexRoot + "/Eraser/eraser1_Normal_DirectX.jpg"), 0.15f);

            var ally = new GameObject(allyName);
            ally.transform.SetParent(root, false);
            ally.transform.SetPositionAndRotation(GroundPoint(xz.x, xz.y), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));

            // Eraser model lying flat, long side along +Z, 80% of the player's size.
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(EraserModelPath));
            model.transform.SetParent(ally.transform, false);
            int longAxis = LongestAxis(eraserBounds.size);
            int shortAxis = ShortestAxis(eraserBounds.size);
            model.transform.localRotation = Quaternion.Inverse(Quaternion.LookRotation(Axis(longAxis), Axis(shortAxis)));
            model.transform.localScale *= 0.8f;
            AssignMaterial(model, mat);
            Bounds placed = RendererBounds(model);
            model.transform.position += ally.transform.position + Vector3.up * (placed.extents.y) - placed.center;
            placed = RendererBounds(model);

            var box = ally.AddComponent<BoxCollider>();
            box.center = ally.transform.InverseTransformPoint(placed.center);
            box.size = ally.transform.InverseTransformVector(placed.size);
            box.size = new Vector3(Mathf.Abs(box.size.x), Mathf.Abs(box.size.y), Mathf.Abs(box.size.z));
            var rb = ally.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            AddEyes(ally.transform, new Vector3(0f, placed.size.y + 0.05f, placed.extents.z * 0.6f), 0.15f, 0.22f);

            var agent = ally.AddComponent<NavMeshAgent>();
            agent.radius = 0.8f;
            agent.height = 0.8f;
            agent.acceleration = 30f;
            agent.angularSpeed = 540f;
            agent.stoppingDistance = 1f;
            var allyComponent = ally.AddComponent<AllyEraser>();
            SetSerialized(allyComponent, "allyName", allyName);
            SetLayerRecursively(ally, allyLayer);

            // The pushpin stuck through its middle.
            var pin = new GameObject("PushPin");
            pin.transform.SetParent(ally.transform, false);
            pin.transform.localPosition = new Vector3(0f, placed.size.y, 0f);
            var pinVisual = new GameObject("PinVisual").transform;
            pinVisual.SetParent(pin.transform, false);
            Prim(PrimitiveType.Cylinder, "Needle", pinVisual, new Vector3(0f, -0.2f, 0f), new Vector3(0.08f, 0.5f, 0.08f), pinNeedle, false);
            Prim(PrimitiveType.Cylinder, "Collar", pinVisual, new Vector3(0f, 0.35f, 0f), new Vector3(0.6f, 0.08f, 0.6f), pinHead, false);
            Prim(PrimitiveType.Capsule, "Grip", pinVisual, new Vector3(0f, 0.75f, 0f), new Vector3(0.4f, 0.35f, 0.4f), pinHead, false);
            Prim(PrimitiveType.Sphere, "Head", pinVisual, new Vector3(0f, 1.15f, 0f), new Vector3(0.75f, 0.35f, 0.75f), pinHead, false);
            var pinCollider = pin.AddComponent<CapsuleCollider>();
            pinCollider.radius = 0.55f;
            pinCollider.height = 2.4f;
            pinCollider.center = new Vector3(0f, 0.2f, 0f);
            var pushPin = pin.AddComponent<PushPin>();
            SetSerialized(pushPin, "pinned", allyComponent);
            SetSerialized(pushPin, "pinVisual", pinVisual);
            SetSerialized(pushPin, "radius", 4.5f);
            SetSerialized(allyComponent, "pin", pushPin);
            SetLayerRecursively(pin, 0);
        }
    }
}
