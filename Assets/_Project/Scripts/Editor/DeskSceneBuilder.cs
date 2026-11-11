using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Builds the Phase 0 scene from scratch: Ground/Player layers, model import scale, URP materials,
/// the textured desk terrain, the Player, the orbit camera, the crosshair and the two spawn prefabs.
/// Run it from Tools > Erasers Against Pencils > Build Phase 0 Scene. It overwrites Desk.unity.
/// </summary>
public static partial class DeskSceneBuilder
{
    private const string Root = "Assets/_Project";
    private const string EraserModelPath = Root + "/Art/Models/Eraser/eraser1_Low.fbx";
    private const string PencilModelPath = Root + "/Art/Models/Pencil/Pencil.fbx";
    private const string TexRoot = Root + "/Art/Textures";
    private const string SourceScenePath = "Assets/Scenes/SampleScene.unity";
    private const string ScenePath = Root + "/Scenes/Desk.unity";

    private const float EraserLength = 2f;   // 5 cm eraser
    private const float PencilLength = 7.5f; // 19 cm pencil
    private const float TerrainSize = 250f;
    private const float TerrainHeight = 60f;
    private const int HeightmapResolution = 257;

    [MenuItem("Tools/Erasers Against Pencils/Build Desk Scene")]
    public static void Build()
    {
        int groundLayer = EnsureLayer("Ground");
        int playerLayer = EnsureLayer("Player");

        // Models: scale so the eraser is ~2 units and the pencil ~7.5 units long.
        FitModelScale(EraserModelPath, EraserLength);
        FitModelScale(PencilModelPath, PencilLength);

        // Textures and materials.
        MarkNormalMap(TexRoot + "/Eraser/eraser1_Normal_DirectX.jpg", flipGreen: true);
        MarkNormalMap(TexRoot + "/Pencil/Pencil_normal.png", flipGreen: false);
        MarkNormalMap(TexRoot + "/Paper/Paper004_1K-JPG_NormalGL.jpg", flipGreen: false);
        MarkNormalMap(TexRoot + "/Wood/Wood049_1K-JPG_NormalGL.jpg", flipGreen: false);

        Material eraserMat = MakeLit(Root + "/Materials/Eraser.mat", new Color(1f, 0.72f, 0.8f), // pink eraser
            Tex(TexRoot + "/Eraser/eraser1_Base_color.jpg"), Tex(TexRoot + "/Eraser/eraser1_Normal_DirectX.jpg"), 0.15f);
        Material pencilMat = MakeLit(Root + "/Materials/Pencil.mat", Color.white,
            Tex(TexRoot + "/Pencil/Pencil_albedo.jpeg"), Tex(TexRoot + "/Pencil/Pencil_normal.png"), 0.35f);
        Material crumbMat = MakeLit(Root + "/Materials/RubberCrumb.mat", new Color(1f, 0.45f, 0.62f), null, null, 0.1f);

        // Prefabs.
        GameObject crumbPrefab = BuildRubberCrumbPrefab(crumbMat);
        GameObject stakePrefab = BuildPencilStakePrefab(pencilMat);

        // Scene: start from the URP sample scene (camera, light, global volume) and build on it.
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
        {
            AssetDatabase.DeleteAsset(ScenePath);
        }
        AssetDatabase.CopyAsset(SourceScenePath, ScenePath);
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GroundLayer = groundLayer;
        PlayerLayer = playerLayer;
        PencilMaterial = pencilMat;
        Terrain terrain = BuildTerrain(groundLayer);
        DeskTerrain = terrain;
        GameObject player = BuildPlayer(terrain, playerLayer, eraserMat);
        PlayerObject = player;
        SetUpCamera(player, groundLayer, crumbPrefab, stakePrefab);
        BuildCrosshair();

        // Weeks 2+: one section per feature group (see DeskSceneBuilder.*.cs).
        BuildCoreSection();
        BuildPlayerSection();
        BuildCombatSection();
        BuildRosterSection();

        SetLayerRecursively(player, playerLayer);
        PrefabUtility.SaveAsPrefabAssetAndConnect(player, Root + "/Prefabs/Player.prefab", InteractionMode.AutomatedAction);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AddSceneToBuildFirst(ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("DeskSceneBuilder: built " + ScenePath);
    }

    // ---------- Shared context for section files ----------

    private static int GroundLayer;
    private static int PlayerLayer;
    private static Terrain DeskTerrain;
    private static GameObject PlayerObject;
    private static Material PencilMaterial;

    /// <summary>World position on the terrain surface at (x, z), plus an optional lift.</summary>
    private static Vector3 GroundPoint(float x, float z, float lift = 0f)
    {
        var p = new Vector3(x, 0f, z);
        p.y = DeskTerrain.SampleHeight(p) + DeskTerrain.transform.position.y + lift;
        return p;
    }

    /// <summary>A plain URP/Lit colour material saved under Materials/.</summary>
    private static Material ColorMat(string name, Color color, float smoothness = 0.3f)
    {
        return MakeLit(Root + "/Materials/" + name + ".mat", color, null, null, smoothness);
    }

    /// <summary>A primitive with a material, parented, positioned locally, collider optional.</summary>
    private static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale,
        Material material, bool keepCollider = true, Vector3? localEuler = null)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (parent != null)
        {
            go.transform.SetParent(parent, false);
        }
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        go.transform.localEulerAngles = localEuler ?? Vector3.zero;
        go.GetComponent<Renderer>().sharedMaterial = material;
        if (!keepCollider)
        {
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }
        return go;
    }

    private static GameObject SavePrefab(GameObject go, string name)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, Root + "/Prefabs/" + name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static void SetSerialized(Object target, string field, object value)
    {
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(field);
        if (prop == null)
        {
            Debug.LogError($"DeskSceneBuilder: no field '{field}' on {target.GetType().Name}");
            return;
        }
        switch (value)
        {
            case Object o: prop.objectReferenceValue = o; break;
            case float f: prop.floatValue = f; break;
            case int i when prop.propertyType == SerializedPropertyType.LayerMask: prop.intValue = i; break;
            case int i: prop.intValue = i; break;
            case bool b: prop.boolValue = b; break;
            case string s: prop.stringValue = s; break;
            case Color c: prop.colorValue = c; break;
            case Vector3 v: prop.vector3Value = v; break;
            case System.Enum e: prop.enumValueIndex = System.Convert.ToInt32(e); break;
            case null: prop.objectReferenceValue = null; break;
            default: Debug.LogError($"DeskSceneBuilder: unsupported value for {field}"); break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Assigns an array of object references to a serialized array/list field.</summary>
    private static void SetSerializedArray(Object target, string field, IList<Object> values)
    {
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(field);
        prop.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++)
        {
            prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Layers ----------

    private static int EnsureLayer(string layerName)
    {
        int existing = LayerMask.NameToLayer(layerName);
        if (existing >= 0)
        {
            return existing;
        }

        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty slot = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(slot.stringValue))
            {
                slot.stringValue = layerName;
                tagManager.ApplyModifiedPropertiesWithoutUndo();
                return i;
            }
        }
        throw new System.InvalidOperationException("No free user layer for " + layerName);
    }

    private static void SetLayerRecursively(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }

    // ---------- Models ----------

    private static void FitModelScale(string path, float targetLength)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.SaveAndReimport();

        for (int pass = 0; pass < 2; pass++)
        {
            float longest = MaxComponent(MeasureModel(path).size);
            if (longest <= 0f || Mathf.Abs(longest - targetLength) / targetLength < 0.01f)
            {
                return;
            }
            importer.globalScale *= targetLength / longest;
            importer.SaveAndReimport();
        }
    }

    private static Bounds MeasureModel(string path)
    {
        var temp = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        temp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        Bounds bounds = RendererBounds(temp);
        Object.DestroyImmediate(temp);
        return bounds;
    }

    private static Bounds RendererBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return new Bounds(go.transform.position, Vector3.zero);
        }
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }
        return bounds;
    }

    private static float MaxComponent(Vector3 v) => Mathf.Max(v.x, Mathf.Max(v.y, v.z));

    private static int LongestAxis(Vector3 v) => v.x >= v.y && v.x >= v.z ? 0 : (v.y >= v.z ? 1 : 2);

    private static int ShortestAxis(Vector3 v) => v.x <= v.y && v.x <= v.z ? 0 : (v.y <= v.z ? 1 : 2);

    private static Vector3 Axis(int index) => index == 0 ? Vector3.right : (index == 1 ? Vector3.up : Vector3.forward);

    private static void AssignMaterial(GameObject go, Material material)
    {
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
            for (int i = 0; i < mats.Length; i++)
            {
                mats[i] = material;
            }
            r.sharedMaterials = mats;
        }
    }

    // ---------- Textures and materials ----------

    private static Texture2D Tex(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);

    private static void MarkNormalMap(string path, bool flipGreen)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null)
        {
            return;
        }
        if (importer.textureType != TextureImporterType.NormalMap || importer.flipGreenChannel != flipGreen)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.flipGreenChannel = flipGreen; // DirectX normal maps store green inverted
            importer.SaveAndReimport();
        }
    }

    private static Material MakeLit(string path, Color color, Texture2D baseMap, Texture2D normalMap, float smoothness)
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(lit);
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = lit;
        material.SetColor("_BaseColor", color);
        material.SetTexture("_BaseMap", baseMap);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", 0f);
        if (normalMap != null)
        {
            material.SetTexture("_BumpMap", normalMap);
            material.EnableKeyword("_NORMALMAP");
        }
        else
        {
            material.SetTexture("_BumpMap", null);
            material.DisableKeyword("_NORMALMAP");
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    // ---------- Prefabs ----------

    private static GameObject BuildRubberCrumbPrefab(Material material)
    {
        GameObject crumb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        crumb.name = "RubberCrumb";
        crumb.transform.localScale = Vector3.one * 0.4f;
        crumb.GetComponent<Renderer>().sharedMaterial = material;
        var body = crumb.AddComponent<Rigidbody>();
        body.mass = 0.05f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(crumb, Root + "/Prefabs/RubberCrumb.prefab");
        Object.DestroyImmediate(crumb);
        return prefab;
    }

    /// <summary>
    /// Empty parent whose origin is the pencil's tip; the pencil model points straight down (-Y),
    /// sunk slightly so it looks stabbed into the desk.
    /// </summary>
    private static GameObject BuildPencilStakePrefab(Material material)
    {
        const float sinkDepth = 0.3f;

        var stake = new GameObject("PencilStake");
        var pencil = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PencilModelPath));
        pencil.name = "Pencil";
        pencil.transform.SetParent(stake.transform, false);
        AssignMaterial(pencil, material);

        // Find the long axis and which end is the sharpened tip (the narrower end).
        List<Vector3> points = CollectVertices(pencil);
        Bounds bounds = RendererBounds(pencil);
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
        bool tipAtMax = radiusAtMax < radiusAtMin;
        Vector3 tipDirection = Axis(longAxis) * (tipAtMax ? 1f : -1f);
        Vector3 tipPoint = bounds.center;
        tipPoint[longAxis] = tipAtMax ? max : min;

        Quaternion pointDown = Quaternion.FromToRotation(tipDirection, Vector3.down);
        pencil.transform.localRotation = pointDown;
        pencil.transform.localPosition = -(pointDown * tipPoint) + Vector3.down * sinkDepth;

        float length = max - min;
        var capsule = stake.AddComponent<CapsuleCollider>();
        capsule.direction = 1;
        capsule.height = length;
        capsule.radius = Mathf.Max(0.05f, maxRadius);
        capsule.center = new Vector3(0f, length * 0.5f - sinkDepth, 0f);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(stake, Root + "/Prefabs/PencilStake.prefab");
        Object.DestroyImmediate(stake);
        Debug.Log($"DeskSceneBuilder: pencil long axis {longAxis}, tip at {(tipAtMax ? "max" : "min")} end " +
                  $"(end radii {radiusAtMin:F3} / {radiusAtMax:F3}).");
        return prefab;
    }

    private static List<Vector3> CollectVertices(GameObject go)
    {
        var points = new List<Vector3>();
        foreach (MeshFilter filter in go.GetComponentsInChildren<MeshFilter>())
        {
            Mesh mesh = filter.sharedMesh;
            if (mesh == null) continue;
            Matrix4x4 toWorld = filter.transform.localToWorldMatrix;
            foreach (Vector3 v in mesh.vertices)
            {
                points.Add(toWorld.MultiplyPoint3x4(v));
            }
        }
        return points;
    }

    // ---------- Terrain ----------

    private static Terrain BuildTerrain(int groundLayer)
    {
        var paperLayer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(Root + "/Art/Paper.terrainlayer");
        if (paperLayer == null)
        {
            paperLayer = new TerrainLayer();
            AssetDatabase.CreateAsset(paperLayer, Root + "/Art/Paper.terrainlayer");
        }
        paperLayer.diffuseTexture = Tex(TexRoot + "/Paper/Paper004_1K-JPG_Color.jpg");
        paperLayer.normalMapTexture = Tex(TexRoot + "/Paper/Paper004_1K-JPG_NormalGL.jpg");
        paperLayer.tileSize = new Vector2(12f, 12f);
        paperLayer.smoothness = 0.05f;
        EditorUtility.SetDirty(paperLayer);

        const string dataPath = Root + "/Settings/DeskTerrainData.asset";
        if (AssetDatabase.LoadAssetAtPath<TerrainData>(dataPath) != null)
        {
            AssetDatabase.DeleteAsset(dataPath);
        }
        var data = new TerrainData
        {
            heightmapResolution = HeightmapResolution,
            size = new Vector3(TerrainSize, TerrainHeight, TerrainSize),
        };
        data.SetHeights(0, 0, GenerateHeights());
        data.terrainLayers = new[] { paperLayer };
        AssetDatabase.CreateAsset(data, dataPath);

        GameObject terrainGO = Terrain.CreateTerrainGameObject(data);
        terrainGO.name = "Desk Terrain";
        terrainGO.transform.position = new Vector3(-TerrainSize * 0.5f, 0f, -TerrainSize * 0.5f);
        SetLayerRecursively(terrainGO, groundLayer);
        return terrainGO.GetComponent<Terrain>();
    }

    /// <summary>Gentle paper wrinkles everywhere, a few lumpy "crumpled paper" hills, flat around the spawn.</summary>
    private static float[,] GenerateHeights()
    {
        int res = HeightmapResolution;
        var heights = new float[res, res];
        // (x, z) in world units relative to the terrain center, radius, height in units.
        Vector4[] hills =
        {
            new Vector4(40f, 30f, 18f, 7f),
            new Vector4(-45f, 50f, 22f, 9f),
            new Vector4(-60f, -35f, 16f, 6f),
            new Vector4(25f, -60f, 20f, 8f),
            new Vector4(75f, -10f, 14f, 5f),
            new Vector4(-15f, 85f, 15f, 6f),
            new Vector4(85f, 75f, 25f, 10f),
        };

        for (int zi = 0; zi < res; zi++)
        {
            for (int xi = 0; xi < res; xi++)
            {
                float x = xi / (float)(res - 1) * TerrainSize - TerrainSize * 0.5f;
                float z = zi / (float)(res - 1) * TerrainSize - TerrainSize * 0.5f;

                float wrinkles = (Mathf.PerlinNoise(x * 0.035f + 11.3f, z * 0.035f + 7.1f) - 0.5f) * 1.2f;
                float height = 1f + wrinkles;

                foreach (Vector4 hill in hills)
                {
                    float d = Vector2.Distance(new Vector2(x, z), new Vector2(hill.x, hill.y)) / hill.z;
                    if (d < 1f)
                    {
                        float falloff = 0.5f * (1f + Mathf.Cos(d * Mathf.PI)); // smooth dome
                        float crumple = 0.75f + 0.5f * Mathf.PerlinNoise(x * 0.18f + hill.x, z * 0.18f + hill.y);
                        height += hill.w * falloff * crumple;
                    }
                }

                // Keep the spawn area around the center flat.
                float spawnBlend = Mathf.InverseLerp(10f, 20f, new Vector2(x, z).magnitude);
                height = Mathf.Lerp(1f, height, spawnBlend);

                heights[zi, xi] = height / TerrainHeight;
            }
        }
        return heights;
    }

    // ---------- Player ----------

    private static GameObject BuildPlayer(Terrain terrain, int playerLayer, Material eraserMat)
    {
        var spawn = new Vector3(PlayerSpawn.x, 0f, PlayerSpawn.y);
        float groundY = terrain.SampleHeight(spawn) + terrain.transform.position.y;

        var player = new GameObject("Player");
        player.transform.position = new Vector3(spawn.x, groundY + 1.5f, spawn.z);

        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(EraserModelPath));
        model.name = "EraserModel";
        model.transform.SetParent(player.transform, false);
        AssignMaterial(model, eraserMat);

        // Long side faces +Z, thinnest side is vertical (the eraser lies flat).
        Bounds raw = MeasureModel(EraserModelPath);
        int longAxis = LongestAxis(raw.size);
        int shortAxis = ShortestAxis(raw.size);
        if (shortAxis == longAxis) shortAxis = (longAxis + 1) % 3;
        model.transform.localRotation = Quaternion.Inverse(Quaternion.LookRotation(Axis(longAxis), Axis(shortAxis)));

        // Center the model on the Player pivot.
        Bounds placed = RendererBounds(model);
        model.transform.position += player.transform.position - placed.center;
        placed = RendererBounds(model);

        var box = player.AddComponent<BoxCollider>();
        box.center = player.transform.InverseTransformPoint(placed.center);
        box.size = placed.size;

        var body = player.AddComponent<Rigidbody>();
        body.mass = 1f;
        body.collisionDetectionMode = CollisionDetectionMode.Continuous;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        player.AddComponent<EraserPlayerController>();
        SetLayerRecursively(player, playerLayer);
        return player;
    }

    // ---------- Camera and UI ----------

    private static void SetUpCamera(GameObject player, int groundLayer, GameObject crumbPrefab, GameObject stakePrefab)
    {
        Camera cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
        cam.transform.SetPositionAndRotation(player.transform.position + new Vector3(0f, 4f, -8f), Quaternion.Euler(20f, 0f, 0f));
        cam.nearClipPlane = 0.1f;

        if (!cam.TryGetComponent(out ThirdPersonOrbitCamera orbit)) orbit = cam.gameObject.AddComponent<ThirdPersonOrbitCamera>();
        var orbitSo = new SerializedObject(orbit);
        orbitSo.FindProperty("target").objectReferenceValue = player.transform;
        orbitSo.FindProperty("collisionMask").intValue = 1 << groundLayer;
        orbitSo.ApplyModifiedPropertiesWithoutUndo();

        if (!cam.TryGetComponent(out ClickSpawner spawner)) spawner = cam.gameObject.AddComponent<ClickSpawner>();
        var spawnerSo = new SerializedObject(spawner);
        spawnerSo.FindProperty("fixedZPrefab").objectReferenceValue = crumbPrefab;
        spawnerSo.FindProperty("fixedZDistance").floatValue = 12f;
        spawnerSo.FindProperty("raycastPrefab").objectReferenceValue = stakePrefab;
        spawnerSo.FindProperty("spawnLayers").intValue = 1 << groundLayer;
        spawnerSo.FindProperty("blockingLayers").intValue = 1 << LayerMask.NameToLayer("Player");
        spawnerSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildCrosshair()
    {
        var canvasGO = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.layer = LayerMask.NameToLayer("UI");
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        var crosshair = new GameObject("Crosshair", typeof(RectTransform), typeof(Image));
        crosshair.layer = canvasGO.layer;
        var rect = crosshair.GetComponent<RectTransform>();
        rect.SetParent(canvasGO.transform, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(8f, 8f);

        var image = crosshair.GetComponent<Image>();
        image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        image.color = Color.white;
        image.raycastTarget = false;
    }

    private static void AddSceneToBuildFirst(string path)
    {
        var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(path, true) };
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
        {
            if (s.path != path) scenes.Add(s);
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
