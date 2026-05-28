using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BergstadtCityBuilder
{
    private const string ScenePath = "Assets/Scenes/Bergstadt/Bergstadt_Map_V1.unity";
    private const string GeneratedFolder = "Assets/Scenes/Bergstadt/Generated";

    private static readonly Vector3 UpRoad = new Vector3(0f, 0.055f, 0f);
    private static readonly Vector3 UpMark = new Vector3(0f, 0.13f, 0f);

    private static Material roadMaterial;
    private static Material highwayMaterial;
    private static Material localRoadMaterial;
    private static Material crosswalkMaterial;
    private static Material laneMaterial;
    private static Material grassMaterial;
    private static Material forestMaterial;
    private static Material mountainMaterial;
    private static Material waterMaterial;
    private static Material plazaMaterial;
    private static Material buildingMaterial;
    private static Material roofMaterial;
    private static Material glassMaterial;
    private static Material industrialMaterial;
    private static Material signBlueMaterial;
    private static Material signRedMaterial;
    private static Material signYellowMaterial;
    private static Material signalRedMaterial;
    private static Material signalYellowMaterial;
    private static Material signalGreenMaterial;
    private static Material poleMaterial;

    [MenuItem("Tools/Bergstadt/Build Map V1")]
    public static void BuildMapV1()
    {
        EnsureFolders();
        LoadMaterials();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "Bergstadt_Map_V1";

        var root = new GameObject("Bergstadt Driving Simulator Map V1");
        CreateLighting(root.transform);
        CreateTerrain(root.transform);
        CreateWaterAndNaturalBorders(root.transform);
        CreateRoadNetwork(root.transform);
        CreateDistricts(root.transform);
        CreateIntersections(root.transform);
        CreateTrafficRoutes(root.transform);
        CreateScenarioZones(root.transform);
        CreatePlayerAndVehicles(root.transform);
        CreateOverviewCamera(root.transform);
        CreateMapMetadata(root.transform);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Bergstadt map generated at {ScenePath}");
    }

    private static void EnsureFolders()
    {
        EnsureFolder("Assets", "Scenes");
        EnsureFolder("Assets/Scenes", "Bergstadt");
        EnsureFolder("Assets/Scenes/Bergstadt", "Generated");
        EnsureFolder("Assets", "Scripts");
        EnsureFolder("Assets/Scripts", "Bergstadt");
    }

    private static void EnsureFolder(string parent, string child)
    {
        var path = $"{parent}/{child}";
        if (!AssetDatabase.IsValidFolder(path))
        {
            AssetDatabase.CreateFolder(parent, child);
        }
    }

    private static void LoadMaterials()
    {
        roadMaterial = LoadOrCreateMaterial(
            "Assets/Vehicle/Vehicle Physics Pro/Sample Assets/Art/Models/Pixelactive City/Materials/Road Tarmac.mat",
            "Bergstadt_Road_Asphalt",
            new Color(0.095f, 0.105f, 0.11f));
        highwayMaterial = LoadOrCreateMaterial(
            "Assets/Vehicle/Vehicle Physics Pro/Sample Assets/Art/Models/Pixelactive City/Materials/Highway Road Color.mat",
            "Bergstadt_Autobahn_BlueGrey",
            new Color(0.075f, 0.095f, 0.12f));
        localRoadMaterial = LoadOrCreateMaterial(
            "Assets/Vehicle/Vehicle Physics Pro/Sample Assets/Art/Models/Pixelactive City/Materials/Basic Road Color.mat",
            "Bergstadt_Local_Road",
            new Color(0.13f, 0.13f, 0.12f));
        crosswalkMaterial = LoadOrCreateMaterial(
            "Assets/Vehicle/Vehicle Physics Pro/Sample Assets/Art/Models/Pixelactive City/Materials/Basic Road Cross Walk.mat",
            "Bergstadt_Crosswalk",
            new Color(0.88f, 0.86f, 0.78f));

        laneMaterial = CreateGeneratedMaterial("Lane_Markings", new Color(0.92f, 0.91f, 0.82f));
        grassMaterial = CreateGeneratedMaterial("Terrain_Grass", new Color(0.36f, 0.52f, 0.27f));
        forestMaterial = CreateGeneratedMaterial("Forest_Dark_Green", new Color(0.16f, 0.34f, 0.16f));
        mountainMaterial = CreateGeneratedMaterial("Mountain_Rock_Grass", new Color(0.36f, 0.32f, 0.25f));
        waterMaterial = CreateGeneratedMaterial("River_Water", new Color(0.22f, 0.52f, 0.62f, 0.72f), true);
        plazaMaterial = CreateGeneratedMaterial("Plaza_Stone", new Color(0.56f, 0.54f, 0.49f));
        buildingMaterial = CreateGeneratedMaterial("Building_Warm_Plaster", new Color(0.72f, 0.68f, 0.59f));
        roofMaterial = CreateGeneratedMaterial("German_Red_Roof", new Color(0.49f, 0.14f, 0.08f));
        glassMaterial = CreateGeneratedMaterial("Office_Glass", new Color(0.18f, 0.32f, 0.38f, 0.92f), true);
        industrialMaterial = CreateGeneratedMaterial("Industrial_Concrete", new Color(0.46f, 0.49f, 0.5f));
        signBlueMaterial = CreateGeneratedMaterial("Sign_Blue", new Color(0.04f, 0.22f, 0.52f));
        signRedMaterial = CreateGeneratedMaterial("Sign_Red", new Color(0.74f, 0.08f, 0.06f));
        signYellowMaterial = CreateGeneratedMaterial("Sign_Yellow", new Color(0.95f, 0.76f, 0.15f));
        signalRedMaterial = CreateGeneratedMaterial("Signal_Red", new Color(1f, 0.02f, 0.01f));
        signalYellowMaterial = CreateGeneratedMaterial("Signal_Yellow", new Color(1f, 0.74f, 0.05f));
        signalGreenMaterial = CreateGeneratedMaterial("Signal_Green", new Color(0.1f, 0.9f, 0.25f));
        poleMaterial = CreateGeneratedMaterial("Signal_Pole_Dark", new Color(0.04f, 0.045f, 0.05f));
    }

    private static Material LoadOrCreateMaterial(string path, string fallbackName, Color color)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        return material != null ? material : CreateGeneratedMaterial(fallbackName, color);
    }

    private static Material CreateGeneratedMaterial(string name, Color color, bool transparent = false)
    {
        var path = $"{GeneratedFolder}/{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            return existing;
        }

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        var material = new Material(shader)
        {
            name = name,
            color = color
        };

        if (transparent)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Mode", 3f);
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_ALPHABLEND_ON");
            material.renderQueue = 3000;
        }

        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void CreateLighting(Transform parent)
    {
        RenderSettings.ambientLight = new Color(0.64f, 0.68f, 0.72f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.67f, 0.75f, 0.78f);
        RenderSettings.fogDensity = 0.00045f;

        var sun = new GameObject("Sun - clear German spring afternoon");
        sun.transform.SetParent(parent);
        sun.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
        var light = sun.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.25f;
        light.color = new Color(1f, 0.95f, 0.88f);
        light.shadows = LightShadows.Soft;
    }

    private static void CreateTerrain(Transform parent)
    {
        var dataPath = $"{GeneratedFolder}/Bergstadt_Terrain.asset";
        var terrainData = AssetDatabase.LoadAssetAtPath<TerrainData>(dataPath);
        if (terrainData == null)
        {
            terrainData = new TerrainData
            {
                heightmapResolution = 257,
                size = new Vector3(4096f, 260f, 4096f),
                alphamapResolution = 256,
                baseMapResolution = 256
            };
            AssetDatabase.CreateAsset(terrainData, dataPath);
        }

        var resolution = terrainData.heightmapResolution;
        var heights = new float[resolution, resolution];
        for (var y = 0; y < resolution; y++)
        {
            for (var x = 0; x < resolution; x++)
            {
                var nx = Mathf.Lerp(-1f, 1f, x / (resolution - 1f));
                var nz = Mathf.Lerp(-1f, 1f, y / (resolution - 1f));
                var northForest = Mathf.SmoothStep(0.54f, 1f, nz) * 0.09f;
                var southWestHills = Gaussian(nx, nz, -0.72f, -0.72f, 0.46f, 0.32f) * 0.42f;
                var southEastHills = Gaussian(nx, nz, 0.82f, -0.82f, 0.44f, 0.34f) * 0.33f;
                var riverCut = Gaussian(nx, nz, 0.22f, -0.52f, 1.1f, 0.09f) * 0.08f;
                var cityBasin = Gaussian(nx, nz, 0f, 0f, 0.55f, 0.5f) * 0.04f;
                var wave = (Mathf.Sin(nx * 18f) + Mathf.Cos(nz * 16f)) * 0.006f;
                heights[y, x] = Mathf.Clamp01(0.018f + northForest + southWestHills + southEastHills - riverCut - cityBasin + wave);
            }
        }
        terrainData.SetHeights(0, 0, heights);

        var terrainObject = Terrain.CreateTerrainGameObject(terrainData);
        terrainObject.name = "Terrain - Bergstadt valley, mountains, forest";
        terrainObject.transform.position = new Vector3(-2048f, -12f, -2048f);
        terrainObject.transform.SetParent(parent);
        var terrain = terrainObject.GetComponent<Terrain>();
        terrain.drawInstanced = true;
        terrain.heightmapPixelError = 8f;
        terrain.basemapDistance = 1000f;
        terrain.materialTemplate = null;
    }

    private static float Gaussian(float x, float z, float cx, float cz, float sx, float sz)
    {
        var dx = (x - cx) / sx;
        var dz = (z - cz) / sz;
        return Mathf.Exp(-(dx * dx + dz * dz));
    }

    private static void CreateWaterAndNaturalBorders(Transform parent)
    {
        var nature = new GameObject("Natural Borders - river, hills, forest");
        nature.transform.SetParent(parent);

        CreateCube("World grass base", new Vector3(0f, -0.45f, 0f), new Vector3(4096f, 0.1f, 4096f), grassMaterial, nature.transform);
        var river = CreateCube("River Sued", new Vector3(260f, 0.2f, -1160f), new Vector3(2400f, 0.04f, 95f), waterMaterial, nature.transform);
        river.transform.rotation = Quaternion.Euler(0f, -8f, 0f);

        CreateForestPatch("Nordwest Wald", nature.transform, new Vector2(-1660f, 1320f), 44, 360f);
        CreateForestPatch("Nordost Wald", nature.transform, new Vector2(1520f, 1280f), 54, 430f);
        CreateForestPatch("Bergwald Hills", nature.transform, new Vector2(-1450f, -1320f), 64, 520f);
        CreateForestPatch("Suedost Auenwald", nature.transform, new Vector2(1480f, -1060f), 38, 350f);

        CreateMountainMarker("Bergwald ridge west", new Vector3(-1580f, 55f, -1480f), new Vector3(520f, 120f, 380f), nature.transform);
        CreateMountainMarker("Bergwald ridge east", new Vector3(1420f, 42f, -1370f), new Vector3(520f, 95f, 330f), nature.transform);
    }

    private static void CreateForestPatch(string name, Transform parent, Vector2 center, int count, float radius)
    {
        var group = new GameObject(name);
        group.transform.SetParent(parent);
        for (var i = 0; i < count; i++)
        {
            var t = i * 2.399963f;
            var r = radius * Mathf.Sqrt((i + 0.5f) / count);
            var x = center.x + Mathf.Cos(t) * r;
            var z = center.y + Mathf.Sin(t) * r;
            CreateTree(new Vector3(x, 0f, z), group.transform, 0.8f + (i % 5) * 0.1f);
        }
    }

    private static void CreateTree(Vector3 position, Transform parent, float scale)
    {
        var trunk = CreateCylinder("tree trunk", position + new Vector3(0f, 2.4f * scale, 0f), 0.45f * scale, 4.8f * scale, mountainMaterial, parent);
        var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        crown.name = "tree crown";
        crown.transform.SetParent(parent);
        crown.transform.position = position + new Vector3(0f, 6.4f * scale, 0f);
        crown.transform.localScale = new Vector3(4.2f * scale, 5.2f * scale, 4.2f * scale);
        SetMaterial(crown, forestMaterial);
    }

    private static void CreateMountainMarker(string name, Vector3 position, Vector3 scale, Transform parent)
    {
        var mountain = GameObject.CreatePrimitive(PrimitiveType.Cube);
        mountain.name = name;
        mountain.transform.SetParent(parent);
        mountain.transform.position = position;
        mountain.transform.localScale = scale;
        mountain.transform.rotation = Quaternion.Euler(0f, 18f, 0f);
        SetMaterial(mountain, mountainMaterial);
    }

    private static void CreateRoadNetwork(Transform parent)
    {
        var roads = new GameObject("Road Network - right-hand German traffic");
        roads.transform.SetParent(parent);

        CreateRoadPath(roads.transform, "A8 Nord Autobahn", "A8", BergstadtRoadType.Autobahn, 38f, 3, 130f, true, highwayMaterial,
            new Vector3(-2100f, 0f, 1510f), new Vector3(-1350f, 0f, 1560f), new Vector3(-650f, 0f, 1485f), new Vector3(130f, 0f, 1530f), new Vector3(920f, 0f, 1575f), new Vector3(2100f, 0f, 1515f));

        CreateRoadPath(roads.transform, "Autobahn west ramp", "A8-W-Ramp", BergstadtRoadType.Arterial, 15f, 1, 70f, true, roadMaterial,
            new Vector3(-720f, 0f, 1500f), new Vector3(-650f, 0f, 1210f), new Vector3(-520f, 0f, 920f));
        CreateRoadPath(roads.transform, "Autobahn east ramp", "A8-E-Ramp", BergstadtRoadType.Arterial, 15f, 1, 70f, true, roadMaterial,
            new Vector3(790f, 0f, 1555f), new Vector3(720f, 0f, 1230f), new Vector3(610f, 0f, 925f));

        CreateRingRoad(roads.transform);

        CreateRoadPath(roads.transform, "B27 West East Arterial", "B27", BergstadtRoadType.Arterial, 22f, 2, 60f, true, roadMaterial,
            new Vector3(-2100f, 0f, 245f), new Vector3(-1250f, 0f, 250f), new Vector3(-360f, 0f, 250f), new Vector3(420f, 0f, 250f), new Vector3(1210f, 0f, 245f), new Vector3(2100f, 0f, 250f));

        CreateRoadPath(roads.transform, "Hauptstrasse North South", "H1", BergstadtRoadType.Arterial, 18f, 1, 50f, true, roadMaterial,
            new Vector3(0f, 0f, 1300f), new Vector3(0f, 0f, 800f), new Vector3(0f, 0f, 250f), new Vector3(0f, 0f, -300f), new Vector3(-95f, 0f, -875f));

        CreateRoadPath(roads.transform, "Suedallee City Connector", "S1", BergstadtRoadType.Arterial, 17f, 1, 50f, true, roadMaterial,
            new Vector3(-1120f, 0f, -1025f), new Vector3(-650f, 0f, -785f), new Vector3(-185f, 0f, -380f), new Vector3(460f, 0f, 45f), new Vector3(1175f, 0f, 485f));

        CreateRoadPath(roads.transform, "Bergstrasse Hairpins", "M1", BergstadtRoadType.Mountain, 11f, 1, 60f, false, localRoadMaterial,
            new Vector3(-1775f, 0f, -1660f), new Vector3(-1450f, 0f, -1320f), new Vector3(-1170f, 0f, -950f), new Vector3(-1400f, 0f, -600f), new Vector3(-1000f, 0f, -275f), new Vector3(-1230f, 0f, 120f));

        CreateRoadPath(roads.transform, "Sued Service and Tunnel Road", "M2", BergstadtRoadType.Service, 11f, 1, 60f, false, localRoadMaterial,
            new Vector3(-1775f, 0f, -1660f), new Vector3(-880f, 0f, -1745f), new Vector3(-120f, 0f, -1650f), new Vector3(580f, 0f, -1470f), new Vector3(1240f, 0f, -1325f), new Vector3(2100f, 0f, -1400f));

        CreateTunnel(new Vector3(520f, 1.8f, -1488f), new Vector3(420f, 45f, 52f), roads.transform);
        CreateLocalGrid(roads.transform, "Weststadt Zone 30", "W", new Rect(-1560f, -200f, 800f, 960f), 4, 4, 8f, 30f, true);
        CreateLocalGrid(roads.transform, "Altstadt Local Grid", "A", new Rect(-560f, -395f, 1120f, 1025f), 4, 4, 8f, 30f, true);
        CreateLocalGrid(roads.transform, "Neustadt Commercial Grid", "N", new Rect(760f, 40f, 760f, 725f), 3, 3, 9f, 50f, true);
        CreateLocalGrid(roads.transform, "Industriepark Grid", "I", new Rect(850f, -960f, 820f, 640f), 3, 3, 12f, 50f, true);

        CreateRoadPath(roads.transform, "Training Campus Internal Course", "TC", BergstadtRoadType.Training, 8f, 1, 20f, false, localRoadMaterial,
            new Vector3(-1380f, 0f, -960f), new Vector3(-1080f, 0f, -920f), new Vector3(-820f, 0f, -990f), new Vector3(-900f, 0f, -1160f), new Vector3(-1250f, 0f, -1180f), new Vector3(-1380f, 0f, -960f));
    }

    private static void CreateRingRoad(Transform parent)
    {
        var points = new List<Vector3>();
        const int segments = 44;
        for (var i = 0; i <= segments; i++)
        {
            var angle = Mathf.PI * 2f * i / segments;
            var x = Mathf.Cos(angle) * 1030f;
            var z = 170f + Mathf.Sin(angle) * 830f;
            points.Add(new Vector3(x, 0f, z));
        }

        CreateRoadPath(parent, "Ringstrasse B27", "B27-Ring", BergstadtRoadType.RingRoad, 26f, 2, 70f, true, roadMaterial, points.ToArray());
    }

    private static void CreateLocalGrid(Transform parent, string name, string idPrefix, Rect rect, int verticalRoads, int horizontalRoads, float width, float speed, bool rightBeforeLeft)
    {
        var group = new GameObject(name);
        group.transform.SetParent(parent);

        for (var i = 0; i < verticalRoads; i++)
        {
            var x = Mathf.Lerp(rect.xMin, rect.xMax, verticalRoads == 1 ? 0.5f : i / (verticalRoads - 1f));
            CreateRoadPath(group.transform, $"{name} north-south {i + 1}", $"{idPrefix}-NS-{i + 1}", BergstadtRoadType.Local, width, 1, speed, !rightBeforeLeft, localRoadMaterial,
                new Vector3(x, 0f, rect.yMin), new Vector3(x, 0f, rect.yMax));
        }

        for (var i = 0; i < horizontalRoads; i++)
        {
            var z = Mathf.Lerp(rect.yMin, rect.yMax, horizontalRoads == 1 ? 0.5f : i / (horizontalRoads - 1f));
            CreateRoadPath(group.transform, $"{name} east-west {i + 1}", $"{idPrefix}-EW-{i + 1}", BergstadtRoadType.Local, width, 1, speed, !rightBeforeLeft, localRoadMaterial,
                new Vector3(rect.xMin, 0f, z), new Vector3(rect.xMax, 0f, z));
        }
    }

    private static GameObject CreateRoadPath(Transform parent, string name, string roadId, BergstadtRoadType roadType, float width, int lanesPerDirection, float speedLimit, bool priority, Material material, params Vector3[] points)
    {
        var group = new GameObject(name);
        group.transform.SetParent(parent);
        var roadData = group.AddComponent<BergstadtRoadSegment>();
        roadData.roadId = roadId;
        roadData.displayName = name;
        roadData.roadType = roadType;
        roadData.lanesPerDirection = lanesPerDirection;
        roadData.speedLimitKmh = speedLimit;
        roadData.priorityRoad = priority;
        roadData.protocolNotes = BuildRoadProtocolText(roadType, speedLimit, priority);

        for (var i = 0; i < points.Length - 1; i++)
        {
            var start = points[i] + UpRoad;
            var end = points[i + 1] + UpRoad;
            CreateRoadSegmentMesh($"{roadId} segment {i + 1}", start, end, width, material, group.transform);
            if (roadType != BergstadtRoadType.Local && roadType != BergstadtRoadType.Training)
            {
                CreateDashedLine(start + UpMark, end + UpMark, 0f, group.transform, $"{roadId} center dashes");
            }

            if (lanesPerDirection >= 2)
            {
                var offset = Vector3.Cross((end - start).normalized, Vector3.up).normalized * (width * 0.22f);
                CreateDashedLine(start + offset + UpMark, end + offset + UpMark, 0f, group.transform, $"{roadId} lane dashes +");
                CreateDashedLine(start - offset + UpMark, end - offset + UpMark, 0f, group.transform, $"{roadId} lane dashes -");
            }
        }

        return group;
    }

    private static string BuildRoadProtocolText(BergstadtRoadType roadType, float speedLimit, bool priority)
    {
        var protocol = $"Right-hand traffic. Target speed limit {speedLimit:0} km/h.";
        if (priority)
        {
            protocol += " Priority road unless an intersection controller overrides it.";
        }

        switch (roadType)
        {
            case BergstadtRoadType.Autobahn:
                return protocol + " Autobahn training: merge, keep right, safe following distance, emergency corridor.";
            case BergstadtRoadType.RingRoad:
                return protocol + " Ring route for main AI circulation and medium-density traffic.";
            case BergstadtRoadType.Local:
                return protocol + " Local streets use Zone 30 behavior and right-before-left where unsigned.";
            case BergstadtRoadType.Mountain:
                return protocol + " Mountain road: hairpins, gradients, low grip, tunnel light transition.";
            case BergstadtRoadType.Training:
                return protocol + " Closed training route for first driving lessons.";
            default:
                return protocol;
        }
    }

    private static void CreateRoadSegmentMesh(string name, Vector3 start, Vector3 end, float width, Material material, Transform parent)
    {
        var direction = end - start;
        var length = direction.magnitude;
        if (length <= 0.01f)
        {
            return;
        }

        var road = CreateCube(name, (start + end) * 0.5f, new Vector3(width, 0.1f, length), material, parent);
        road.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
    }

    private static void CreateDashedLine(Vector3 start, Vector3 end, float lateralOffset, Transform parent, string name)
    {
        var direction = end - start;
        var length = direction.magnitude;
        if (length < 4f)
        {
            return;
        }

        var forward = direction.normalized;
        var right = Vector3.Cross(Vector3.up, forward).normalized;
        var dashLength = 9f;
        var gap = 12f;
        for (var dist = 6f; dist < length - 3f; dist += dashLength + gap)
        {
            var center = start + forward * (dist + dashLength * 0.5f) + right * lateralOffset;
            var dash = CreateCube(name, center, new Vector3(0.28f, 0.035f, dashLength), laneMaterial, parent);
            dash.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
        }
    }

    private static void CreateTunnel(Vector3 position, Vector3 scale, Transform parent)
    {
        var tunnel = CreateCube("Sued tunnel portal and covered section", position, scale, poleMaterial, parent);
        tunnel.transform.rotation = Quaternion.Euler(0f, 11f, 0f);
        CreateLabel("Tunnel light transition", position + new Vector3(-80f, 48f, 0f), parent, 18f, Color.white);
    }

    private static void CreateDistricts(Transform parent)
    {
        var districts = new GameObject("Districts and City Structure");
        districts.transform.SetParent(parent);

        CreateDistrictBase("Altstadt - old town core", new Vector3(0f, 0.09f, 115f), new Vector3(980f, 0.08f, 770f), plazaMaterial, districts.transform);
        CreateDistrictBase("Weststadt - Zone 30 residential", new Vector3(-1160f, 0.09f, 260f), new Vector3(780f, 0.08f, 880f), grassMaterial, districts.transform);
        CreateDistrictBase("Neustadt - office and shopping", new Vector3(1130f, 0.09f, 410f), new Vector3(760f, 0.08f, 720f), plazaMaterial, districts.transform);
        CreateDistrictBase("Industriepark - logistics", new Vector3(1260f, 0.09f, -640f), new Vector3(870f, 0.08f, 640f), industrialMaterial, districts.transform);
        CreateDistrictBase("Training Campus", new Vector3(-1090f, 0.1f, -1010f), new Vector3(680f, 0.08f, 470f), plazaMaterial, districts.transform);

        CreateAltstadt(districts.transform);
        CreateWeststadt(districts.transform);
        CreateNeustadt(districts.transform);
        CreateIndustriepark(districts.transform);
        CreateTrainingCampus(districts.transform);
    }

    private static void CreateDistrictBase(string name, Vector3 position, Vector3 scale, Material material, Transform parent)
    {
        CreateCube(name, position, scale, material, parent);
    }

    private static void CreateAltstadt(Transform parent)
    {
        var group = new GameObject("Altstadt landmarks and blocks");
        group.transform.SetParent(parent);

        CreateCube("Rathausplatz pedestrian square", new Vector3(0f, 0.18f, 250f), new Vector3(190f, 0.08f, 150f), plazaMaterial, group.transform);
        CreateLabel("Rathausplatz", new Vector3(-78f, 8f, 250f), group.transform, 16f, Color.black);
        CreateBuilding("Rathaus", new Vector3(-170f, 0f, 335f), new Vector3(90f, 44f, 70f), 0f, group.transform, buildingMaterial, roofMaterial, true);
        CreateBuilding("Bahnhof", new Vector3(-310f, 0f, 78f), new Vector3(170f, 30f, 55f), 0f, group.transform, buildingMaterial, roofMaterial, true);
        CreateBuilding("Hospital", new Vector3(-355f, 0f, -250f), new Vector3(130f, 42f, 78f), 0f, group.transform, new Color(0.82f, 0.74f, 0.7f), roofMaterial, true);
        CreateBuilding("Police HQ", new Vector3(370f, 0f, -240f), new Vector3(120f, 38f, 75f), 0f, group.transform, new Color(0.62f, 0.68f, 0.72f), roofMaterial, true);

        for (var ix = -2; ix <= 2; ix++)
        {
            for (var iz = -2; iz <= 2; iz++)
            {
                if (Mathf.Abs(ix) <= 1 && iz == 0)
                {
                    continue;
                }

                var pos = new Vector3(ix * 180f + 18f * (iz % 2), 0f, iz * 125f + 250f);
                if (Vector3.Distance(pos, Vector3.zero) < 130f)
                {
                    continue;
                }

                var height = 20f + ((ix + iz + 8) % 4) * 7f;
                CreateBuilding($"Altstadt mixed-use block {ix},{iz}", pos, new Vector3(92f, height, 62f), (ix + iz) * 6f, group.transform, buildingMaterial, roofMaterial, true);
            }
        }
    }

    private static void CreateWeststadt(Transform parent)
    {
        var group = new GameObject("Weststadt residential and school zone");
        group.transform.SetParent(parent);

        CreateBuilding("Grundschule Weststadt", new Vector3(-1420f, 0f, 370f), new Vector3(125f, 26f, 75f), 0f, group.transform, new Color(0.82f, 0.77f, 0.61f), roofMaterial, true);
        CreateLabel("Zone 30 Schule", new Vector3(-1495f, 8f, 465f), group.transform, 14f, Color.black);

        for (var x = -1500f; x <= -810f; x += 150f)
        {
            for (var z = -80f; z <= 675f; z += 165f)
            {
                if (Mathf.Abs(x + 1420f) < 80f && Mathf.Abs(z - 370f) < 105f)
                {
                    continue;
                }

                var rotation = ((int)(x + z) % 2 == 0) ? 0f : 90f;
                CreateBuilding("Weststadt row house", new Vector3(x, 0f, z), new Vector3(58f, 17f, 44f), rotation, group.transform, new Color(0.76f, 0.73f, 0.64f), roofMaterial, true);
            }
        }
    }

    private static void CreateNeustadt(Transform parent)
    {
        var group = new GameObject("Neustadt commercial blocks");
        group.transform.SetParent(parent);

        CreateBuilding("Einkaufszentrum", new Vector3(900f, 0f, 365f), new Vector3(210f, 34f, 110f), 0f, group.transform, new Color(0.64f, 0.62f, 0.58f), glassMaterial, false);
        CreateLabel("Neustadt", new Vector3(925f, 12f, 535f), group.transform, 18f, Color.black);

        for (var x = 930f; x <= 1450f; x += 175f)
        {
            for (var z = 85f; z <= 710f; z += 205f)
            {
                var height = 38f + ((int)(x + z) % 3) * 16f;
                CreateBuilding("Neustadt office", new Vector3(x, 0f, z), new Vector3(92f, height, 84f), 0f, group.transform, glassMaterial, roofMaterial, false);
            }
        }
    }

    private static void CreateIndustriepark(Transform parent)
    {
        var group = new GameObject("Industriepark logistics yards");
        group.transform.SetParent(parent);

        CreateBuilding("Truck yard loading hall", new Vector3(1020f, 0f, -610f), new Vector3(220f, 28f, 95f), 0f, group.transform, industrialMaterial, poleMaterial, false);
        CreateBuilding("Logistics Depot", new Vector3(1390f, 0f, -735f), new Vector3(260f, 34f, 130f), 0f, group.transform, industrialMaterial, poleMaterial, false);
        CreateCube("Truck reversing practice pad", new Vector3(1060f, 0.16f, -835f), new Vector3(260f, 0.08f, 120f), plazaMaterial, group.transform);
        CreateLabel("Truck yard", new Vector3(960f, 9f, -826f), group.transform, 15f, Color.black);
    }

    private static void CreateTrainingCampus(Transform parent)
    {
        var group = new GameObject("Training Campus details");
        group.transform.SetParent(parent);

        CreateCube("P+R lesson start parking", new Vector3(-1280f, 0.16f, -815f), new Vector3(240f, 0.08f, 120f), plazaMaterial, group.transform);
        CreateLabel("P+R Start", new Vector3(-1350f, 8f, -785f), group.transform, 15f, Color.black);

        for (var i = 0; i < 8; i++)
        {
            CreateParkingLine(new Vector3(-1370f + i * 28f, 0.22f, -815f), group.transform);
        }

        for (var i = 0; i < 12; i++)
        {
            var conePos = new Vector3(-970f + Mathf.Sin(i * 0.8f) * 85f, 0f, -1040f + i * 19f);
            CreateCone($"training cone {i + 1}", conePos, group.transform);
        }

        CreateCube("Emergency braking strip", new Vector3(-1090f, 0.16f, -1180f), new Vector3(440f, 0.08f, 35f), roadMaterial, group.transform);
        CreateDashedLine(new Vector3(-1300f, 0.23f, -1180f), new Vector3(-885f, 0.23f, -1180f), 0f, group.transform, "braking strip center");
    }

    private static void CreateBuilding(string name, Vector3 groundPosition, Vector3 size, float yaw, Transform parent, Color wallColor, Material roof, bool gabledRoof)
    {
        var wall = CreateCube(name, groundPosition + new Vector3(0f, size.y * 0.5f, 0f), size, CreateGeneratedMaterial($"{name}_Wall", wallColor), parent);
        wall.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        if (gabledRoof)
        {
            CreateGabledRoof($"{name} roof", groundPosition + new Vector3(0f, size.y, 0f), new Vector3(size.x * 1.08f, size.y * 0.28f, size.z * 1.08f), yaw, roof, parent);
        }
        else
        {
            var roofObj = CreateCube($"{name} flat roof", groundPosition + new Vector3(0f, size.y + 1.8f, 0f), new Vector3(size.x * 1.02f, 3.5f, size.z * 1.02f), roof, parent);
            roofObj.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }
    }

    private static void CreateBuilding(string name, Vector3 groundPosition, Vector3 size, float yaw, Transform parent, Material wall, Material roof, bool gabledRoof)
    {
        var body = CreateCube(name, groundPosition + new Vector3(0f, size.y * 0.5f, 0f), size, wall, parent);
        body.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        if (gabledRoof)
        {
            CreateGabledRoof($"{name} roof", groundPosition + new Vector3(0f, size.y, 0f), new Vector3(size.x * 1.08f, size.y * 0.28f, size.z * 1.08f), yaw, roof, parent);
        }
        else
        {
            var roofObj = CreateCube($"{name} flat roof", groundPosition + new Vector3(0f, size.y + 1.8f, 0f), new Vector3(size.x * 1.02f, 3.5f, size.z * 1.02f), roof, parent);
            roofObj.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }
    }

    private static void CreateGabledRoof(string name, Vector3 basePosition, Vector3 size, float yaw, Material material, Transform parent)
    {
        var roof = new GameObject(name);
        roof.transform.SetParent(parent);
        roof.transform.position = basePosition;
        roof.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        var halfWidth = size.x * 0.5f;
        var halfLength = size.z * 0.5f;
        var height = Mathf.Max(size.y, 3f);
        var vertices = new[]
        {
            new Vector3(-halfWidth, 0f, -halfLength),
            new Vector3(halfWidth, 0f, -halfLength),
            new Vector3(0f, height, -halfLength),
            new Vector3(-halfWidth, 0f, halfLength),
            new Vector3(halfWidth, 0f, halfLength),
            new Vector3(0f, height, halfLength)
        };
        var triangles = new[]
        {
            0, 2, 1,
            3, 4, 5,
            0, 3, 5,
            0, 5, 2,
            1, 2, 5,
            1, 5, 4,
            0, 1, 4,
            0, 4, 3
        };

        var mesh = new Mesh
        {
            name = $"{name} Mesh",
            vertices = vertices,
            triangles = triangles
        };
        mesh.RecalculateNormals();

        roof.AddComponent<MeshFilter>().sharedMesh = mesh;
        roof.AddComponent<MeshRenderer>().sharedMaterial = material;
        roof.AddComponent<MeshCollider>().sharedMesh = mesh;
    }

    private static void CreateIntersections(Transform parent)
    {
        var intersections = new GameObject("Intersections and Traffic Protocols");
        intersections.transform.SetParent(parent);

        CreateSignalizedIntersection(intersections.transform, "I1", "Rathausplatz Central Signal", new Vector3(0f, 0f, 250f), true, false, "B27", "H1");
        CreateSignalizedIntersection(intersections.transform, "I2", "Bahnhof West Signal", new Vector3(-360f, 0f, 250f), true, false, "B27", "Altstadt");
        CreateSignalizedIntersection(intersections.transform, "I3", "Altstadt East Signal", new Vector3(420f, 0f, 250f), false, false, "B27", "S1");
        CreateSignalizedIntersection(intersections.transform, "I4", "Bahnhof Tram Crossing", new Vector3(0f, 0f, 610f), true, false, "H1", "T1");
        CreateSignalizedIntersection(intersections.transform, "I5", "Hospital Emergency Junction", new Vector3(-95f, 0f, -300f), false, true, "H1", "Hospital");

        CreateRoundabout(intersections.transform, "R1", "Weststadt Roundabout", new Vector3(-1030f, 0f, 250f), 75f, "B27", "Weststadt", "M1");
        CreateRoundabout(intersections.transform, "R2", "Neustadt Roundabout", new Vector3(1030f, 0f, 250f), 75f, "B27", "Neustadt", "Industriepark");
        CreateSchoolCrossing(intersections.transform, new Vector3(-1420f, 0f, 250f));
        CreateCrosswalk(new Vector3(0f, 0.22f, 250f), 22f, 0f, intersections.transform);
        CreateCrosswalk(new Vector3(-360f, 0.22f, 250f), 22f, 0f, intersections.transform);
        CreateCrosswalk(new Vector3(420f, 0.22f, 250f), 22f, 0f, intersections.transform);
        CreateCrosswalk(new Vector3(-1420f, 0.22f, 250f), 16f, 0f, intersections.transform);

        CreateSignBoard("A8 Autobahn", new Vector3(-690f, 8f, 1260f), signBlueMaterial, intersections.transform);
        CreateSignBoard("Zone 30", new Vector3(-1510f, 8f, 120f), signRedMaterial, intersections.transform);
        CreateSignBoard("Vorfahrt B27", new Vector3(-580f, 8f, 305f), signYellowMaterial, intersections.transform);
        CreateSignBoard("Industriepark", new Vector3(870f, 8f, -210f), signBlueMaterial, intersections.transform);
        CreateSignBoard("Bergstrasse", new Vector3(-1280f, 8f, -120f), signYellowMaterial, intersections.transform);
    }

    private static void CreateSignalizedIntersection(Transform parent, string id, string name, Vector3 position, bool tramPriority, bool emergencyOverride, params string[] connectedRoads)
    {
        var intersection = new GameObject($"{id} - {name}");
        intersection.transform.SetParent(parent);
        intersection.transform.position = position;
        var controller = intersection.AddComponent<BergstadtIntersectionController>();
        controller.intersectionId = id;
        controller.displayName = name;
        controller.controlType = BergstadtTrafficControlType.TrafficLight;
        controller.connectedRoadIds = connectedRoads;
        controller.speedLimitKmh = 50f;
        controller.tramPriority = tramPriority;
        controller.emergencyOverride = emergencyOverride;
        controller.protocolNotes = "Signalized German-style junction. Vehicle traffic drives right, turning vehicles yield to pedestrians and cyclists. Tram/emergency priority flags can be used by the future controller.";

        CreateTrafficLight(position + new Vector3(-26f, 0f, -26f), 45f, intersection.transform);
        CreateTrafficLight(position + new Vector3(26f, 0f, 26f), 225f, intersection.transform);
        CreateLabel(id, position + new Vector3(10f, 8f, -38f), intersection.transform, 14f, Color.black);
    }

    private static void CreateRoundabout(Transform parent, string id, string name, Vector3 position, float radius, params string[] connectedRoads)
    {
        var intersection = new GameObject($"{id} - {name}");
        intersection.transform.SetParent(parent);
        intersection.transform.position = position;
        var controller = intersection.AddComponent<BergstadtIntersectionController>();
        controller.intersectionId = id;
        controller.displayName = name;
        controller.controlType = BergstadtTrafficControlType.Roundabout;
        controller.connectedRoadIds = connectedRoads;
        controller.speedLimitKmh = 30f;
        controller.protocolNotes = "Yield to traffic already in the roundabout. Use right indicator before exiting. Pedestrian islands should stop vehicles before entry.";

        var points = new List<Vector3>();
        for (var i = 0; i <= 32; i++)
        {
            var angle = Mathf.PI * 2f * i / 32f;
            points.Add(position + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
        }

        CreateRoadPath(intersection.transform, $"{id} circulating lane", id, BergstadtRoadType.RingRoad, 15f, 1, 30f, false, roadMaterial, points.ToArray());
        var island = CreateCylinder($"{id} planted island", position + new Vector3(0f, 0.08f, 0f), radius * 0.55f, 0.15f, grassMaterial, intersection.transform);
        island.transform.localScale = new Vector3(radius * 1.1f, 0.15f, radius * 1.1f);
        CreateLabel(id, position + new Vector3(-18f, 8f, 0f), intersection.transform, 14f, Color.black);
    }

    private static void CreateSchoolCrossing(Transform parent, Vector3 position)
    {
        var crossing = new GameObject("I6 - School Crossing");
        crossing.transform.SetParent(parent);
        crossing.transform.position = position;
        var controller = crossing.AddComponent<BergstadtIntersectionController>();
        controller.intersectionId = "I6";
        controller.displayName = "School Crossing";
        controller.controlType = BergstadtTrafficControlType.ZebraCrossing;
        controller.connectedRoadIds = new[] { "W-NS-1", "B27" };
        controller.speedLimitKmh = 30f;
        controller.protocolNotes = "Pedestrians have priority. Approach at 30 km/h or below and check between parked cars.";
        CreateSignBoard("Schule 30", position + new Vector3(-46f, 8f, 48f), signRedMaterial, crossing.transform);
    }

    private static void CreateCrosswalk(Vector3 position, float roadWidth, float yaw, Transform parent)
    {
        for (var i = -3; i <= 3; i++)
        {
            var stripe = CreateCube("zebra stripe", position + new Vector3(i * 2.2f, 0f, 0f), new Vector3(1.1f, 0.035f, roadWidth), crosswalkMaterial, parent);
            stripe.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }
    }

    private static void CreateTrafficLight(Vector3 position, float yaw, Transform parent)
    {
        var pole = CreateCylinder("traffic light pole", position + new Vector3(0f, 3f, 0f), 0.18f, 6f, poleMaterial, parent);
        pole.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        var head = CreateCube("traffic light head", position + new Vector3(0f, 6.2f, 0f), new Vector3(1.2f, 2.7f, 0.45f), poleMaterial, parent);
        head.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        var forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        CreateSignalLamp("red lamp", position + new Vector3(0f, 7.05f, 0f) + forward * 0.28f, signalRedMaterial, parent);
        CreateSignalLamp("yellow lamp", position + new Vector3(0f, 6.25f, 0f) + forward * 0.28f, signalYellowMaterial, parent);
        CreateSignalLamp("green lamp", position + new Vector3(0f, 5.45f, 0f) + forward * 0.28f, signalGreenMaterial, parent);
    }

    private static void CreateSignalLamp(string name, Vector3 position, Material material, Transform parent)
    {
        var lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        lamp.name = name;
        lamp.transform.SetParent(parent);
        lamp.transform.position = position;
        lamp.transform.localScale = Vector3.one * 0.38f;
        SetMaterial(lamp, material);
    }

    private static void CreateTrafficRoutes(Transform parent)
    {
        var group = new GameObject("AI Traffic Routes - placeholder traffic");
        group.transform.SetParent(parent);

        var commuter = CreateRoute(group.transform, "TR-Commute-B27", "Commuter loop B27/Ring", 46f,
            new Vector3(-1500f, 0.35f, 250f), new Vector3(-1030f, 0.35f, 250f), new Vector3(-350f, 0.35f, 250f), new Vector3(0f, 0.35f, 250f), new Vector3(420f, 0.35f, 250f), new Vector3(1030f, 0.35f, 250f), new Vector3(1500f, 0.35f, 250f), new Vector3(920f, 0.35f, 880f), new Vector3(0f, 0.35f, 1000f), new Vector3(-920f, 0.35f, 880f));
        var delivery = CreateRoute(group.transform, "TR-Delivery-Neustadt", "Delivery van route", 32f,
            new Vector3(830f, 0.35f, 65f), new Vector3(1450f, 0.35f, 65f), new Vector3(1450f, 0.35f, 690f), new Vector3(910f, 0.35f, 690f), new Vector3(900f, 0.35f, 365f));
        var truck = CreateRoute(group.transform, "TR-Truck-Industrie", "Truck depot loop", 24f,
            new Vector3(930f, 0.35f, -320f), new Vector3(1620f, 0.35f, -320f), new Vector3(1620f, 0.35f, -900f), new Vector3(930f, 0.35f, -900f));
        var bus = CreateRoute(group.transform, "TR-Bus-Tram-Priority", "Bus/tram priority corridor", 28f,
            new Vector3(-450f, 0.35f, 250f), new Vector3(-280f, 0.35f, 250f), new Vector3(0f, 0.35f, 250f), new Vector3(360f, 0.35f, 250f), new Vector3(720f, 0.35f, 290f), new Vector3(1000f, 0.35f, 350f));

        CreateTrafficVehicle("commuter traffic car", commuter, new Vector3(-1480f, 1f, 250f), Color.blue, group.transform);
        CreateTrafficVehicle("delivery van traffic", delivery, new Vector3(850f, 1f, 65f), Color.white, group.transform);
        CreateTrafficVehicle("industrial truck traffic", truck, new Vector3(950f, 1.2f, -320f), Color.gray, group.transform, true);
        CreateTrafficVehicle("bus priority traffic", bus, new Vector3(-430f, 1.2f, 250f), new Color(0.95f, 0.78f, 0.12f), group.transform, true);
    }

    private static BergstadtAiRoute CreateRoute(Transform parent, string routeId, string displayName, float speed, params Vector3[] points)
    {
        var routeObject = new GameObject($"{routeId} - {displayName}");
        routeObject.transform.SetParent(parent);
        var route = routeObject.AddComponent<BergstadtAiRoute>();
        route.routeId = routeId;
        route.displayName = displayName;
        route.targetSpeedKmh = speed;
        route.loop = true;
        route.waypoints = new Transform[points.Length];

        for (var i = 0; i < points.Length; i++)
        {
            var waypoint = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            waypoint.name = $"{routeId} waypoint {i + 1:00}";
            waypoint.transform.SetParent(routeObject.transform);
            waypoint.transform.position = points[i];
            waypoint.transform.localScale = Vector3.one * 3f;
            SetMaterial(waypoint, signBlueMaterial);
            route.waypoints[i] = waypoint.transform;
        }

        var line = routeObject.AddComponent<LineRenderer>();
        line.positionCount = points.Length + 1;
        for (var i = 0; i < points.Length; i++)
        {
            line.SetPosition(i, points[i] + new Vector3(0f, 0.5f, 0f));
        }
        line.SetPosition(points.Length, points[0] + new Vector3(0f, 0.5f, 0f));
        line.widthMultiplier = 1.2f;
        line.sharedMaterial = signBlueMaterial;

        return route;
    }

    private static void CreateTrafficVehicle(string name, BergstadtAiRoute route, Vector3 position, Color color, Transform parent, bool large = false)
    {
        var mat = CreateGeneratedMaterial($"{name}_mat", color);
        var car = CreateCube(name, position, large ? new Vector3(3.2f, 2.1f, 8.5f) : new Vector3(2.2f, 1.5f, 4.7f), mat, parent);
        car.AddComponent<BergstadtSimpleTrafficVehicle>().route = route;
    }

    private static void CreateScenarioZones(Transform parent)
    {
        var scenarios = new GameObject("Scenario Zones and Scoring Areas");
        scenarios.transform.SetParent(parent);

        CreateScenario(scenarios.transform, "SC-01", "School zone pedestrian yield", BergstadtScenarioType.SchoolZone, new Vector3(-1420f, 4f, 250f), new Vector3(150f, 8f, 120f), 30f, "Approach school crossing at or below 30 km/h, scan parked cars, yield to pedestrians.", new Color(1f, 0.58f, 0.12f, 0.22f));
        CreateScenario(scenarios.transform, "SC-02", "Autobahn merge", BergstadtScenarioType.AutobahnMerge, new Vector3(-650f, 4f, 1210f), new Vector3(260f, 8f, 180f), 80f, "Check mirrors, indicate, match speed, merge to the right lane safely.", new Color(0.2f, 0.56f, 1f, 0.22f));
        CreateScenario(scenarios.transform, "SC-03", "Rathausplatz pedestrians and tram", BergstadtScenarioType.PedestrianCrossing, new Vector3(0f, 4f, 250f), new Vector3(250f, 8f, 190f), 30f, "Obey signal phases, protect pedestrians, and respect tram/bus preemption.", new Color(0.25f, 0.85f, 0.65f, 0.22f));
        CreateScenario(scenarios.transform, "SC-04", "Neustadt roundabout", BergstadtScenarioType.Roundabout, new Vector3(1030f, 4f, 250f), new Vector3(190f, 8f, 190f), 30f, "Yield before entry, choose lane early, signal right when exiting.", new Color(0.95f, 0.76f, 0.18f, 0.22f));
        CreateScenario(scenarios.transform, "SC-05", "Truck reversing yard", BergstadtScenarioType.TruckYard, new Vector3(1060f, 4f, -835f), new Vector3(280f, 8f, 140f), 15f, "Low-speed reversing, mirror checks, wide-turn awareness around heavy vehicles.", new Color(0.6f, 0.6f, 0.6f, 0.28f));
        CreateScenario(scenarios.transform, "SC-06", "Mountain hairpin and tunnel", BergstadtScenarioType.MountainHairpin, new Vector3(-1320f, 4f, -760f), new Vector3(320f, 8f, 320f), 40f, "Select proper gear, brake before hairpin, handle gradients and limited sight distance.", new Color(0.42f, 0.34f, 0.18f, 0.25f));
        CreateScenario(scenarios.transform, "SC-07", "Closed training campus", BergstadtScenarioType.TrainingCourse, new Vector3(-1090f, 4f, -1010f), new Vector3(690f, 8f, 500f), 20f, "Beginner steering, braking, slalom, parking, and wheel/VR calibration.", new Color(0.4f, 0.8f, 1f, 0.2f));
    }

    private static void CreateScenario(Transform parent, string id, string displayName, BergstadtScenarioType type, Vector3 position, Vector3 scale, float speed, string goal, Color color)
    {
        var zone = CreateCube($"{id} - {displayName}", position, scale, CreateGeneratedMaterial($"{id}_Zone", color, true), parent);
        var scenario = zone.AddComponent<BergstadtScenarioZone>();
        scenario.scenarioId = id;
        scenario.displayName = displayName;
        scenario.scenarioType = type;
        scenario.targetSpeedKmh = speed;
        scenario.trainingGoal = goal;
        scenario.gizmoColor = color;
        var collider = zone.GetComponent<BoxCollider>();
        collider.isTrigger = true;
        CreateLabel(id, position + new Vector3(-scale.x * 0.35f, 8f, -scale.z * 0.35f), parent, 12f, Color.black);
    }

    private static void CreatePlayerAndVehicles(Transform parent)
    {
        var vehicles = new GameObject("Player Start and Vehicle Assets");
        vehicles.transform.SetParent(parent);

        var start = new GameObject("Player Start - Training Campus P+R");
        start.transform.SetParent(vehicles.transform);
        start.transform.position = new Vector3(-1325f, 0.5f, -845f);
        start.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

        TryInstantiatePrefab("Assets/Vehicle/Vehicle Physics Pro/Vehicles/Sport Coupe/VPP Sport Coupe.prefab", "VPP Sport Coupe - player start", new Vector3(-1325f, 0.35f, -845f), Quaternion.Euler(0f, 90f, 0f), vehicles.transform);
        TryInstantiatePrefab("Assets/Vehicle/Vehicle Physics Pro/Vehicles/JPickup/VPP JPickup.prefab", "VPP JPickup - industrial training", new Vector3(1010f, 0.35f, -840f), Quaternion.Euler(0f, 0f, 0f), vehicles.transform);
        TryInstantiatePrefab("Assets/Samples/XR Interaction Toolkit/3.0.10/Starter Assets/Prefabs/XR Origin (XR Rig).prefab", "XR Origin - simulator rig placeholder", new Vector3(-1325f, 1f, -850f), Quaternion.Euler(0f, 90f, 0f), vehicles.transform);
    }

    private static void TryInstantiatePrefab(string path, string name, Vector3 position, Quaternion rotation, Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            CreateCube($"{name} missing placeholder", position + Vector3.up, new Vector3(2.2f, 1.5f, 4.6f), signRedMaterial, parent);
            return;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name = name;
        instance.transform.SetParent(parent);
        instance.transform.position = position;
        instance.transform.rotation = rotation;
    }

    private static void CreateOverviewCamera(Transform parent)
    {
        var cameraObject = new GameObject("Overview Camera - map validation");
        cameraObject.transform.SetParent(parent);
        cameraObject.transform.position = new Vector3(0f, 1450f, -1750f);
        cameraObject.transform.rotation = Quaternion.Euler(58f, 0f, 0f);
        var camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 48f;
        camera.farClipPlane = 5200f;
        camera.nearClipPlane = 0.3f;
        cameraObject.AddComponent<AudioListener>();
    }

    private static void CreateMapMetadata(Transform parent)
    {
        var metadata = new GameObject("Map Metadata - Bergstadt V1");
        metadata.transform.SetParent(parent);
        CreateLabel("Bergstadt V1\nGerman-style simulator city\nA8, B27 ring, Altstadt, Zone 30, Industriepark, Bergwald Hills", new Vector3(-1960f, 35f, 1830f), metadata.transform, 22f, Color.black);
    }

    private static void CreateParkingLine(Vector3 position, Transform parent)
    {
        CreateCube("parking line", position, new Vector3(0.35f, 0.035f, 95f), laneMaterial, parent);
    }

    private static void CreateCone(string name, Vector3 position, Transform parent)
    {
        var cone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cone.name = name;
        cone.transform.SetParent(parent);
        cone.transform.position = position + new Vector3(0f, 0.55f, 0f);
        cone.transform.localScale = new Vector3(0.6f, 0.55f, 0.6f);
        SetMaterial(cone, signRedMaterial);
    }

    private static void CreateSignBoard(string text, Vector3 position, Material material, Transform parent)
    {
        CreateCylinder($"{text} sign pole", position + new Vector3(0f, -3.2f, 0f), 0.12f, 6.4f, poleMaterial, parent);
        var board = CreateCube($"{text} sign board", position, new Vector3(18f, 9f, 0.8f), material, parent);
        CreateLabel(text, position + new Vector3(-7.5f, 0.1f, -0.55f), board.transform, 1.2f, Color.white);
    }

    private static void CreateLabel(string text, Vector3 position, Transform parent, float size, Color color)
    {
        var label = new GameObject($"Label - {text.Split('\n')[0]}");
        label.transform.SetParent(parent);
        label.transform.position = position;
        label.transform.rotation = Quaternion.Euler(70f, 0f, 0f);
        var mesh = label.AddComponent<TextMesh>();
        mesh.text = text;
        mesh.fontSize = 48;
        mesh.characterSize = size / 48f;
        mesh.anchor = TextAnchor.MiddleLeft;
        mesh.alignment = TextAlignment.Left;
        mesh.color = color;
    }

    private static GameObject CreateCube(string name, Vector3 position, Vector3 scale, Material material, Transform parent)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent);
        cube.transform.position = position;
        cube.transform.localScale = scale;
        SetMaterial(cube, material);
        return cube;
    }

    private static GameObject CreateCylinder(string name, Vector3 position, float radius, float height, Material material, Transform parent)
    {
        var cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cylinder.name = name;
        cylinder.transform.SetParent(parent);
        cylinder.transform.position = position;
        cylinder.transform.localScale = new Vector3(radius, height * 0.5f, radius);
        SetMaterial(cylinder, material);
        return cylinder;
    }

    private static void SetMaterial(GameObject gameObject, Material material)
    {
        var renderer = gameObject.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
        }
    }
}
