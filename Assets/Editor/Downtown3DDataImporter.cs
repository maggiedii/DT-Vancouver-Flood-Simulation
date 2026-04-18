using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Downtown3DDataImporter
{
    private const string DowntownScenePath = "Assets/Scenes/VancouverFlood_Downtown3D.unity";
    private const string TextureAssetFolder = "Assets/GIS/Textures";
    private const string MaterialAssetFolder = "Assets/GIS/Materials";
    private const float ChunkSizeMeters = 250f;
    private const string FacadeTextureAssetPath = TextureAssetFolder + "/DowntownFacadeWindows.png";
    private const string FacadeGlassMaterialPath = MaterialAssetFolder + "/DowntownFacadeGlass.mat";
    private const string FacadeConcreteMaterialPath = MaterialAssetFolder + "/DowntownFacadeConcrete.mat";
    private const string RoofMaterialPath = MaterialAssetFolder + "/DowntownRoof.mat";
    private const string WaterMaterialPath = MaterialAssetFolder + "/DowntownWater.mat";
    private const string WaterSurfaceTexturePath = TextureAssetFolder + "/DowntownWaterSurface.png";
    private const string WaterNormalTexturePath = TextureAssetFolder + "/DowntownWaterNormal.png";

    [MenuItem("Tools/Flood Visualizer/Import Downtown 3D Data")]
    public static void ImportDowntown3DData()
    {
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string processedRoot = Path.Combine(projectRoot, "GIS_Data", "Processed", "VancouverDowntown");
        string metadataPath = Path.Combine(processedRoot, "metadata", "downtown_scene_metadata.json");

        if (!File.Exists(metadataPath))
        {
            Debug.LogError("Missing processed metadata file at " + metadataPath);
            return;
        }

        DowntownSceneMetadata metadata = LoadMetadata(metadataPath);

        Scene scene = EditorSceneManager.OpenScene(DowntownScenePath, OpenSceneMode.Single);

        GameObject terrainRoot = FindOrCreateRoot("DowntownTerrainRoot");
        GameObject buildingsRoot = FindOrCreateRoot("DowntownBuildingsRoot");
        GameObject floodplainRoot = FindOrCreateRoot("DowntownFloodplainRoot");

        ClearChildren(terrainRoot.transform);
        ClearChildren(buildingsRoot.transform);
        ClearChildren(floodplainRoot.transform);

        ImportTerrain(metadata, processedRoot, terrainRoot.transform);
        ConfigureWaterSurface(metadata);
        ImportBuildings(metadata, processedRoot, buildingsRoot.transform);
        ImportFloodplain(metadata, processedRoot, floodplainRoot.transform);
        WireFloodedBuildingVisualizer(buildingsRoot);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("Imported downtown 3D data into " + DowntownScenePath);
    }

    private static DowntownSceneMetadata LoadMetadata(string metadataPath)
    {
        JObject root = JObject.Parse(File.ReadAllText(metadataPath));

        return new DowntownSceneMetadata
        {
            originEasting = ReadDouble(root, "origin_easting"),
            originNorthing = ReadDouble(root, "origin_northing"),
            widthMeters = (float)ReadDouble(root, "width_m"),
            heightMeters = (float)ReadDouble(root, "height_m"),
            sceneZeroLevelMeters = (float)ReadDouble(root, "scene_zero_level_m", 2.0),
            minElevationMeters = (float)ReadDouble(root, "terrain_min_m", 0.0),
            maxElevationMeters = (float)ReadDouble(root, "terrain_max_m", 25.0),
            orthophotoRelativePath = ReadString(root, "orthophoto_png", "orthophoto/downtown_orthophoto.png"),
            heightmapRelativePath = ReadString(root, "heightmap_png", "terrain/downtown_heightmap.png"),
            buildingsRelativePath = ReadString(root, "buildings_geojson", "buildings/downtown_buildings_height.geojson"),
            floodplainRelativePath = ReadString(root, "floodplain_geojson", "floodplain/downtown_floodplain.geojson")
        };
    }

    private static void ImportTerrain(DowntownSceneMetadata metadata, string processedRoot, Transform terrainRoot)
    {
        string orthophotoPath = Path.Combine(processedRoot, metadata.orthophotoRelativePath);
        string heightmapPath = Path.Combine(processedRoot, metadata.heightmapRelativePath);
        Texture2D orthophotoTexture = null;

        if (File.Exists(orthophotoPath))
        {
            orthophotoTexture = CopyTextureIntoProject(orthophotoPath, "downtown_orthophoto");
        }

        if (File.Exists(heightmapPath))
        {
            TryCreateUnityTerrain(metadata, heightmapPath, orthophotoTexture, terrainRoot);
            return;
        }

        CreateTexturedGroundPlane(metadata, orthophotoTexture, terrainRoot);
    }

    private static void TryCreateUnityTerrain(
        DowntownSceneMetadata metadata,
        string heightmapPath,
        Texture2D orthophotoTexture,
        Transform terrainRoot
    )
    {
        byte[] bytes = File.ReadAllBytes(heightmapPath);
        Texture2D heightmapTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        heightmapTexture.LoadImage(bytes, false);

        if (!IsValidTerrainResolution(heightmapTexture.width) || heightmapTexture.width != heightmapTexture.height)
        {
            Debug.LogWarning("Heightmap PNG does not match Unity terrain resolution rules. Falling back to a textured ground plane.");
            CreateTexturedGroundPlane(metadata, orthophotoTexture, terrainRoot);
            return;
        }

        TerrainData terrainData = new TerrainData
        {
            heightmapResolution = heightmapTexture.width,
            size = new Vector3(
                metadata.widthMeters,
                Mathf.Max(1f, metadata.maxElevationMeters - metadata.minElevationMeters),
                metadata.heightMeters)
        };

        float[,] heights = new float[heightmapTexture.height, heightmapTexture.width];

        for (int y = 0; y < heightmapTexture.height; y++)
        {
            for (int x = 0; x < heightmapTexture.width; x++)
            {
                heights[y, x] = heightmapTexture.GetPixel(x, y).grayscale;
            }
        }

        terrainData.SetHeights(0, 0, heights);

        if (orthophotoTexture != null)
        {
            string terrainLayerPath = MaterialAssetFolder + "/DowntownOrthophotoTerrainLayer.terrainlayer";
            TerrainLayer terrainLayer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(terrainLayerPath);

            if (terrainLayer == null)
            {
                terrainLayer = new TerrainLayer();
                terrainLayer.diffuseTexture = orthophotoTexture;
                terrainLayer.tileSize = new Vector2(metadata.widthMeters, metadata.heightMeters);
                terrainLayer.tileOffset = Vector2.zero;
                AssetDatabase.CreateAsset(terrainLayer, terrainLayerPath);
            }
            else
            {
                terrainLayer.diffuseTexture = orthophotoTexture;
                terrainLayer.tileSize = new Vector2(metadata.widthMeters, metadata.heightMeters);
                terrainLayer.tileOffset = Vector2.zero;
                EditorUtility.SetDirty(terrainLayer);
            }

            terrainData.terrainLayers = new[] { terrainLayer };
        }

        string terrainAssetPath = "Assets/GIS/Meshes/DowntownTerrainData.asset";
        TerrainData existingTerrainData = AssetDatabase.LoadAssetAtPath<TerrainData>(terrainAssetPath);
        if (existingTerrainData != null)
        {
            AssetDatabase.DeleteAsset(terrainAssetPath);
        }

        AssetDatabase.CreateAsset(terrainData, terrainAssetPath);

        GameObject terrainObject = Terrain.CreateTerrainGameObject(terrainData);
        terrainObject.name = "DowntownTerrain";
        terrainObject.transform.SetParent(terrainRoot, false);
        terrainObject.transform.position = new Vector3(
            -metadata.widthMeters * 0.5f,
            metadata.minElevationMeters - metadata.sceneZeroLevelMeters,
            -metadata.heightMeters * 0.5f);
    }

    private static void CreateTexturedGroundPlane(DowntownSceneMetadata metadata, Texture2D orthophotoTexture, Transform terrainRoot)
    {
        GameObject ground = new GameObject("DowntownGround");
        ground.transform.SetParent(terrainRoot, false);
        ground.transform.position = new Vector3(0f, metadata.minElevationMeters - metadata.sceneZeroLevelMeters, 0f);

        MeshFilter meshFilter = ground.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = ground.AddComponent<MeshRenderer>();
        meshFilter.sharedMesh = CreateFlatQuad(metadata.widthMeters, metadata.heightMeters);

        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialAssetFolder + "/DowntownGround.mat");

        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, MaterialAssetFolder + "/DowntownGround.mat");
        }

        if (orthophotoTexture != null)
        {
            material = new Material(material);
            material.mainTexture = orthophotoTexture;
            if (material.HasProperty("_BaseMap"))
            {
                material.SetTexture("_BaseMap", orthophotoTexture);
            }
        }

        meshRenderer.sharedMaterial = material;
    }

    private static void ConfigureWaterSurface(DowntownSceneMetadata metadata)
    {
        GameObject water = GameObject.Find("Water");

        if (water == null)
        {
            water = new GameObject("Water");
        }

        water.SetActive(true);
        water.transform.position = new Vector3(0f, 0.05f, 0f);
        water.transform.rotation = Quaternion.identity;
        water.transform.localScale = Vector3.one;

        MeshFilter meshFilter = GetOrAddComponent<MeshFilter>(water);
        MeshRenderer meshRenderer = GetOrAddComponent<MeshRenderer>(water);
        FlowingWaterSurface flowingWaterSurface = GetOrAddComponent<FlowingWaterSurface>(water);

        MeshCollider meshCollider = water.GetComponent<MeshCollider>();
        if (meshCollider != null)
        {
            UnityEngine.Object.DestroyImmediate(meshCollider);
        }

        meshRenderer.sharedMaterial = EnsureWaterMaterial();
        flowingWaterSurface.meshWidth = metadata.widthMeters * 1.35f;
        flowingWaterSurface.meshDepth = metadata.heightMeters * 1.45f;
        flowingWaterSurface.widthSegments = Mathf.Clamp(Mathf.RoundToInt(metadata.widthMeters / 18f), 110, 240);
        flowingWaterSurface.depthSegments = Mathf.Clamp(Mathf.RoundToInt(metadata.heightMeters / 18f), 90, 220);
        flowingWaterSurface.primaryWaveHeight = 0.75f;
        flowingWaterSurface.secondaryWaveHeight = 0.32f;
        flowingWaterSurface.rippleHeight = 0.10f;
        flowingWaterSurface.primaryWaveLength = Mathf.Max(260f, metadata.widthMeters * 0.12f);
        flowingWaterSurface.secondaryWaveLength = 120f;
        flowingWaterSurface.rippleWaveLength = 38f;
        flowingWaterSurface.primarySpeed = 0.28f;
        flowingWaterSurface.secondarySpeed = 0.64f;
        flowingWaterSurface.rippleSpeed = 1.35f;
        flowingWaterSurface.edgeWaveBoost = 1.6f;
        flowingWaterSurface.animateVertexWaves = false;
        flowingWaterSurface.baseTextureScrollSpeed = 0.01f;
        flowingWaterSurface.normalTextureScrollSpeed = 0.025f;

        EditorUtility.SetDirty(meshFilter);
        EditorUtility.SetDirty(meshRenderer);
        EditorUtility.SetDirty(flowingWaterSurface);
    }

    private static Material EnsureWaterMaterial()
    {
        Texture2D baseTexture = EnsureWaterSurfaceTexture();
        Texture2D normalTexture = EnsureWaterNormalTexture();
        Material material = AssetDatabase.LoadAssetAtPath<Material>(WaterMaterialPath);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        if (material == null)
        {
            material = new Material(shader);
            material.name = "DowntownWater";
            AssetDatabase.CreateAsset(material, WaterMaterialPath);
        }

        Color waterColor = new Color(0.34f, 0.58f, 0.80f, 0.62f);

        if (material.HasProperty("_BaseMap"))
        {
            material.SetTexture("_BaseMap", baseTexture);
            material.SetTextureScale("_BaseMap", new Vector2(7f, 7f));
            material.SetColor("_BaseColor", waterColor);
        }

        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", waterColor);
        }

        if (material.HasProperty("_BumpMap"))
        {
            material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_BumpMap", normalTexture);
            material.SetFloat("_BumpScale", 0.85f);
        }

        if (material.HasProperty("_Smoothness"))
        {
            material.SetFloat("_Smoothness", 0.94f);
        }

        if (material.HasProperty("_Metallic"))
        {
            material.SetFloat("_Metallic", 0.02f);
        }

        if (material.HasProperty("_Surface"))
        {
            material.SetFloat("_Surface", 1f);
        }

        if (material.HasProperty("_Blend"))
        {
            material.SetFloat("_Blend", 0f);
        }

        if (material.HasProperty("_SrcBlend"))
        {
            material.SetFloat("_SrcBlend", 5f);
        }

        if (material.HasProperty("_DstBlend"))
        {
            material.SetFloat("_DstBlend", 10f);
        }

        if (material.HasProperty("_ZWrite"))
        {
            material.SetFloat("_ZWrite", 0f);
        }

        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

        if (material.HasProperty("_EmissionColor"))
        {
            material.SetColor("_EmissionColor", new Color(0.05f, 0.13f, 0.18f, 1f) * 0.9f);
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    private static Texture2D EnsureWaterSurfaceTexture()
    {
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(WaterSurfaceTexturePath);
        if (texture != null)
        {
            return texture;
        }

        const int size = 512;
        Texture2D generatedTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "DowntownWaterSurface"
        };

        for (int y = 0; y < size; y++)
        {
            float y01 = y / (float)(size - 1);

            for (int x = 0; x < size; x++)
            {
                float x01 = x / (float)(size - 1);
                float stripeA = Mathf.Sin((x01 * 12f + y01 * 8f) * Mathf.PI);
                float stripeB = Mathf.Sin((x01 * 24f - y01 * 18f) * Mathf.PI);
                float foam = Mathf.SmoothStep(0.45f, 0.95f, (stripeA * 0.5f + stripeB * 0.5f + 1f) * 0.5f);
                Color deep = new Color(0.07f, 0.18f, 0.29f, 1f);
                Color shallow = new Color(0.43f, 0.69f, 0.88f, 1f);
                Color crest = new Color(0.88f, 0.96f, 1f, 1f);
                Color pixel = Color.Lerp(deep, shallow, (stripeA * 0.5f + 0.5f) * 0.6f + 0.2f);
                pixel = Color.Lerp(pixel, crest, foam * 0.35f);
                generatedTexture.SetPixel(x, y, pixel);
            }
        }

        generatedTexture.wrapMode = TextureWrapMode.Repeat;
        generatedTexture.filterMode = FilterMode.Bilinear;
        generatedTexture.Apply();

        byte[] pngBytes = generatedTexture.EncodeToPNG();
        string absolutePath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", WaterSurfaceTexturePath));
        Directory.CreateDirectory(Path.GetDirectoryName(absolutePath));
        File.WriteAllBytes(absolutePath, pngBytes);

        AssetDatabase.ImportAsset(WaterSurfaceTexturePath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(WaterSurfaceTexturePath) as TextureImporter;
        if (importer != null)
        {
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        UnityEngine.Object.DestroyImmediate(generatedTexture);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(WaterSurfaceTexturePath);
    }

    private static Texture2D EnsureWaterNormalTexture()
    {
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(WaterNormalTexturePath);
        if (texture != null)
        {
            return texture;
        }

        const int size = 512;
        float[,] heightValues = new float[size, size];

        for (int y = 0; y < size; y++)
        {
            float y01 = y / (float)(size - 1);

            for (int x = 0; x < size; x++)
            {
                float x01 = x / (float)(size - 1);
                float primary = Mathf.Sin((x01 * 16f + y01 * 11f) * Mathf.PI * 2f);
                float secondary = Mathf.Sin((x01 * 30f - y01 * 24f) * Mathf.PI * 2f);
                heightValues[x, y] = primary * 0.65f + secondary * 0.35f;
            }
        }

        Texture2D generatedTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "DowntownWaterNormal"
        };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float left = heightValues[(x - 1 + size) % size, y];
                float right = heightValues[(x + 1) % size, y];
                float down = heightValues[x, (y - 1 + size) % size];
                float up = heightValues[x, (y + 1) % size];

                Vector3 normal = new Vector3(left - right, 0.45f, down - up).normalized;
                Color encoded = new Color(normal.x * 0.5f + 0.5f, normal.z * 0.5f + 0.5f, normal.y * 0.5f + 0.5f, 1f);
                generatedTexture.SetPixel(x, y, encoded);
            }
        }

        generatedTexture.wrapMode = TextureWrapMode.Repeat;
        generatedTexture.filterMode = FilterMode.Bilinear;
        generatedTexture.Apply();

        byte[] pngBytes = generatedTexture.EncodeToPNG();
        string absolutePath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", WaterNormalTexturePath));
        Directory.CreateDirectory(Path.GetDirectoryName(absolutePath));
        File.WriteAllBytes(absolutePath, pngBytes);

        AssetDatabase.ImportAsset(WaterNormalTexturePath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(WaterNormalTexturePath) as TextureImporter;
        if (importer != null)
        {
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureType = TextureImporterType.NormalMap;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        UnityEngine.Object.DestroyImmediate(generatedTexture);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(WaterNormalTexturePath);
    }

    private static void ImportBuildings(DowntownSceneMetadata metadata, string processedRoot, Transform buildingsRoot)
    {
        string buildingsPath = Path.Combine(processedRoot, metadata.buildingsRelativePath);

        if (!File.Exists(buildingsPath))
        {
            Debug.LogWarning("Processed building GeoJSON not found at " + buildingsPath);
            return;
        }

        Material facadeGlassMaterial = EnsureFacadeMaterial(
            "DowntownFacadeGlass",
            new Color(0.64f, 0.74f, 0.83f, 1f),
            new Color(0.13f, 0.18f, 0.24f, 1f),
            0.90f,
            0.08f,
            1.15f,
            FacadeGlassMaterialPath);

        Material facadeConcreteMaterial = EnsureFacadeMaterial(
            "DowntownFacadeConcrete",
            new Color(0.67f, 0.69f, 0.71f, 1f),
            new Color(0.25f, 0.27f, 0.30f, 1f),
            0.34f,
            0.0f,
            0.95f,
            FacadeConcreteMaterialPath);

        Material roofMaterial = EnsureRoofMaterial();
        Dictionary<string, Transform> chunkRoots = new Dictionary<string, Transform>();

        JObject document = JObject.Parse(File.ReadAllText(buildingsPath));
        JArray features = (JArray)document["features"];

        foreach (JToken feature in features)
        {
            JObject properties = (JObject)feature["properties"];
            JObject geometry = (JObject)feature["geometry"];
            string geometryType = geometry["type"]?.ToString();

            List<Vector2> polygon = geometryType switch
            {
                "Polygon" => ReadExteriorRing((JArray)geometry["coordinates"][0]),
                "MultiPolygon" => ReadExteriorRing((JArray)geometry["coordinates"][0][0]),
                _ => null
            };

            if (polygon == null || polygon.Count < 3)
            {
                continue;
            }

            string buildingId = ReadPropertyString(properties, "building_id", ReadPropertyString(properties, "object_id", Guid.NewGuid().ToString()));
            float baseMeters = ReadPropertyFloat(properties, "base_m", metadata.sceneZeroLevelMeters);
            float roofMeters = ReadPropertyFloat(properties, "roof_m", baseMeters + 8f);
            float heightMeters = ReadPropertyFloat(properties, "height_m", Mathf.Max(1f, roofMeters - baseMeters));
            string landmarkName = ReadPropertyString(properties, "landmark_name", "");

            List<Vector2> localPolygon = new List<Vector2>(polygon.Count);
            Vector2 centroid = Vector2.zero;

            foreach (Vector2 point in polygon)
            {
                Vector2 localPoint = ToCenteredLocalPoint(point, metadata);

                localPolygon.Add(localPoint);
                centroid += localPoint;
            }

            centroid /= localPolygon.Count;
            string chunkKey = Mathf.FloorToInt(centroid.x / ChunkSizeMeters) + "_" + Mathf.FloorToInt(centroid.y / ChunkSizeMeters);

            if (!chunkRoots.TryGetValue(chunkKey, out Transform chunkRoot))
            {
                GameObject chunkObject = new GameObject("Chunk_" + chunkKey);
                chunkObject.transform.SetParent(buildingsRoot, false);
                chunkRoots[chunkKey] = chunkObject.transform;
                chunkRoot = chunkObject.transform;
            }

            GameObject buildingObject = new GameObject("Building_" + buildingId);
            buildingObject.transform.SetParent(chunkRoot, false);

            MeshFilter meshFilter = buildingObject.AddComponent<MeshFilter>();
            MeshRenderer meshRenderer = buildingObject.AddComponent<MeshRenderer>();
            meshFilter.sharedMesh = CreateExtrudedBuildingMesh(localPolygon, baseMeters - metadata.sceneZeroLevelMeters, heightMeters);
            meshRenderer.sharedMaterials = ChooseBuildingMaterials(
                facadeGlassMaterial,
                facadeConcreteMaterial,
                roofMaterial,
                heightMeters,
                landmarkName);

            FloodableBuilding floodableBuilding = buildingObject.AddComponent<FloodableBuilding>();
            floodableBuilding.buildingId = buildingId;
            floodableBuilding.landmarkName = landmarkName;
            floodableBuilding.baseWaterLevelMeters = baseMeters;
            floodableBuilding.roofWaterLevelMeters = roofMeters;
            floodableBuilding.targetRenderers = new[] { meshRenderer };
        }
    }

    private static void ImportFloodplain(DowntownSceneMetadata metadata, string processedRoot, Transform floodplainRoot)
    {
        string floodplainPath = Path.Combine(processedRoot, metadata.floodplainRelativePath);

        if (!File.Exists(floodplainPath))
        {
            return;
        }

        Material floodplainMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialAssetFolder + "/DowntownFloodplain.mat");

        JObject document = JObject.Parse(File.ReadAllText(floodplainPath));
        JArray features = (JArray)document["features"];
        int polygonIndex = 0;

        foreach (JToken feature in features)
        {
            JObject geometry = (JObject)feature["geometry"];
            string geometryType = geometry["type"]?.ToString();

            List<Vector2> polygon = geometryType switch
            {
                "Polygon" => ReadExteriorRing((JArray)geometry["coordinates"][0]),
                "MultiPolygon" => ReadExteriorRing((JArray)geometry["coordinates"][0][0]),
                _ => null
            };

            if (polygon == null || polygon.Count < 3)
            {
                continue;
            }

            List<Vector2> localPolygon = new List<Vector2>(polygon.Count);
            foreach (Vector2 point in polygon)
            {
                localPolygon.Add(ToCenteredLocalPoint(point, metadata));
            }

            GameObject overlayObject = new GameObject("Floodplain_" + polygonIndex++);
            overlayObject.transform.SetParent(floodplainRoot, false);
            overlayObject.transform.position = new Vector3(0f, 0.12f, 0f);

            MeshFilter meshFilter = overlayObject.AddComponent<MeshFilter>();
            MeshRenderer meshRenderer = overlayObject.AddComponent<MeshRenderer>();
            meshFilter.sharedMesh = CreateFlatPolygonMesh(localPolygon);
            meshRenderer.sharedMaterial = floodplainMaterial;
        }
    }

    private static void WireFloodedBuildingVisualizer(GameObject buildingsRoot)
    {
        FloodedBuildingVisualizer visualizer = buildingsRoot.GetComponent<FloodedBuildingVisualizer>();

        if (visualizer == null)
        {
            visualizer = buildingsRoot.AddComponent<FloodedBuildingVisualizer>();
        }

        visualizer.RebuildBuildingList();
        visualizer.waterLevelController = UnityEngine.Object.FindFirstObjectByType<WaterLevelController>(FindObjectsInactive.Include);

        TMP_Text label = GameObject.Find("FloodedBuildingCountLabel")?.GetComponent<TMP_Text>();
        if (label != null)
        {
            visualizer.floodedBuildingCountLabel = label;
        }

        visualizer.ApplyFloodState(true);
    }

    private static Texture2D CopyTextureIntoProject(string sourcePath, string assetFileNameWithoutExtension)
    {
        string extension = Path.GetExtension(sourcePath);
        string destinationAssetPath = TextureAssetFolder + "/" + assetFileNameWithoutExtension + extension;
        string destinationAbsolutePath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", destinationAssetPath));

        Directory.CreateDirectory(Path.GetDirectoryName(destinationAbsolutePath));
        File.Copy(sourcePath, destinationAbsolutePath, true);

        AssetDatabase.ImportAsset(destinationAssetPath, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(destinationAssetPath);
    }

    private static Material[] ChooseBuildingMaterials(
        Material glassFacade,
        Material concreteFacade,
        Material roofMaterial,
        float heightMeters,
        string landmarkName)
    {
        if (!string.IsNullOrWhiteSpace(landmarkName))
        {
            string lowerName = landmarkName.ToLowerInvariant();
            if (lowerName.Contains("harbour") || lowerName.Contains("convention"))
            {
                return new[] { glassFacade, roofMaterial };
            }

            if (lowerName.Contains("bc place") || lowerName.Contains("science world") || lowerName.Contains("canada place"))
            {
                return new[] { concreteFacade, roofMaterial };
            }
        }

        return heightMeters >= 50f
            ? new[] { glassFacade, roofMaterial }
            : new[] { concreteFacade, roofMaterial };
    }

    private static Material EnsureFacadeMaterial(
        string materialName,
        Color facadeTint,
        Color shadowTint,
        float smoothness,
        float metallic,
        float textureTiling,
        string assetPath)
    {
        Texture2D facadeTexture = EnsureFacadeTexture();
        Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        if (material == null)
        {
            material = new Material(shader);
            material.name = materialName;
            AssetDatabase.CreateAsset(material, assetPath);
        }

        if (material.HasProperty("_BaseMap"))
        {
            material.SetTexture("_BaseMap", facadeTexture);
            material.SetTextureScale("_BaseMap", new Vector2(textureTiling, 1f));
            material.SetColor("_BaseColor", facadeTint);
        }

        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", facadeTint);
        }

        if (material.HasProperty("_Smoothness"))
        {
            material.SetFloat("_Smoothness", smoothness);
        }

        if (material.HasProperty("_Metallic"))
        {
            material.SetFloat("_Metallic", metallic);
        }

        if (material.HasProperty("_EmissionColor"))
        {
            material.SetColor("_EmissionColor", shadowTint * 0.06f);
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material EnsureRoofMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(RoofMaterialPath);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        if (material == null)
        {
            material = new Material(shader);
            material.name = "DowntownRoof";
            AssetDatabase.CreateAsset(material, RoofMaterialPath);
        }

        Color roofColor = new Color(0.42f, 0.46f, 0.50f, 1f);

        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", roofColor);
        }

        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", roofColor);
        }

        if (material.HasProperty("_Smoothness"))
        {
            material.SetFloat("_Smoothness", 0.22f);
        }

        if (material.HasProperty("_Metallic"))
        {
            material.SetFloat("_Metallic", 0.05f);
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    private static Texture2D EnsureFacadeTexture()
    {
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(FacadeTextureAssetPath);
        if (texture != null)
        {
            return texture;
        }

        const int size = 512;
        Texture2D generatedTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "DowntownFacadeWindows"
        };

        Color facadeBase = new Color(0.22f, 0.28f, 0.34f, 1f);
        Color facadeAccent = new Color(0.31f, 0.36f, 0.41f, 1f);
        Color windowDark = new Color(0.10f, 0.13f, 0.16f, 1f);
        Color windowLit = new Color(0.83f, 0.88f, 0.93f, 1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int windowCellX = x % 32;
                int windowCellY = y % 48;
                bool mullion = windowCellX < 3 || windowCellY < 4;
                bool horizontalBand = y % 96 < 8;
                bool verticalAccent = x % 128 < 6;
                bool litWindow = ((x / 32) + (y / 48)) % 5 == 0;

                Color pixelColor = facadeBase;

                if (horizontalBand || verticalAccent)
                {
                    pixelColor = facadeAccent;
                }
                else if (!mullion)
                {
                    pixelColor = litWindow ? windowLit : windowDark;
                }

                generatedTexture.SetPixel(x, y, pixelColor);
            }
        }

        generatedTexture.wrapMode = TextureWrapMode.Repeat;
        generatedTexture.filterMode = FilterMode.Bilinear;
        generatedTexture.Apply();

        byte[] pngBytes = generatedTexture.EncodeToPNG();
        string absolutePath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", FacadeTextureAssetPath));
        Directory.CreateDirectory(Path.GetDirectoryName(absolutePath));
        File.WriteAllBytes(absolutePath, pngBytes);

        AssetDatabase.ImportAsset(FacadeTextureAssetPath, ImportAssetOptions.ForceUpdate);

        TextureImporter importer = AssetImporter.GetAtPath(FacadeTextureAssetPath) as TextureImporter;
        if (importer != null)
        {
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        UnityEngine.Object.DestroyImmediate(generatedTexture);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(FacadeTextureAssetPath);
    }

    private static Vector2 ToCenteredLocalPoint(Vector2 point, DowntownSceneMetadata metadata)
    {
        float localX = point.x - (float)metadata.originEasting - (metadata.widthMeters * 0.5f);
        float localY = point.y - (float)metadata.originNorthing - (metadata.heightMeters * 0.5f);
        return new Vector2(localX, localY);
    }

    private static Mesh CreateFlatQuad(float width, float height)
    {
        Mesh mesh = new Mesh { name = "DowntownGroundQuad" };
        float halfWidth = width * 0.5f;
        float halfHeight = height * 0.5f;

        mesh.vertices = new[]
        {
            new Vector3(-halfWidth, 0f, -halfHeight),
            new Vector3(halfWidth, 0f, -halfHeight),
            new Vector3(-halfWidth, 0f, halfHeight),
            new Vector3(halfWidth, 0f, halfHeight)
        };

        mesh.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f)
        };

        mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh CreateFlatPolygonMesh(List<Vector2> polygon)
    {
        List<Vector2> cleanPolygon = EnsureCounterClockwise(polygon);
        List<int> triangles = TriangulatePolygon(cleanPolygon);
        Vector3[] vertices = new Vector3[cleanPolygon.Count];

        for (int i = 0; i < cleanPolygon.Count; i++)
        {
            vertices[i] = new Vector3(cleanPolygon[i].x, 0f, cleanPolygon[i].y);
        }

        Mesh mesh = new Mesh { name = "FloodplainPolygon" };
        mesh.vertices = vertices;
        mesh.triangles = triangles.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh CreateExtrudedBuildingMesh(List<Vector2> polygon, float baseY, float height)
    {
        List<Vector2> cleanPolygon = EnsureCounterClockwise(polygon);
        float safeHeight = Mathf.Max(height, 3f);
        float footprintArea = ComputePolygonArea(cleanPolygon);

        List<Vector2> upperTierPolygon = null;
        List<Vector2> crownPolygon = null;
        float upperTierHeight = 0f;
        float crownHeight = 0f;

        if (safeHeight >= 18f && footprintArea >= 220f && cleanPolygon.Count >= 4)
        {
            upperTierPolygon = CreateInsetPolygon(cleanPolygon, safeHeight >= 90f ? 0.82f : 0.88f);

            if (IsValidBuildingTierPolygon(cleanPolygon, upperTierPolygon))
            {
                upperTierHeight = Mathf.Clamp(safeHeight * 0.18f, 5f, 28f);
            }
            else
            {
                upperTierPolygon = null;
            }
        }

        if (safeHeight >= 52f && upperTierPolygon != null && footprintArea >= 420f)
        {
            crownPolygon = CreateInsetPolygon(upperTierPolygon, 0.82f);

            if (IsValidBuildingTierPolygon(upperTierPolygon, crownPolygon))
            {
                crownHeight = Mathf.Clamp(safeHeight * 0.10f, 4f, 18f);
            }
            else
            {
                crownPolygon = null;
            }
        }

        float mainHeight = Mathf.Max(3f, safeHeight - upperTierHeight - crownHeight);

        List<Vector3> vertices = new List<Vector3>(cleanPolygon.Count * 12);
        List<Vector2> uvs = new List<Vector2>(cleanPolygon.Count * 12);
        List<int> wallTriangles = new List<int>();
        List<int> roofTriangles = new List<int>();

        AppendExtrusion(cleanPolygon, baseY, mainHeight, 14f, 3.3f, vertices, uvs, wallTriangles, roofTriangles);

        float currentRoofY = baseY + mainHeight;
        List<Vector2> topPolygon = cleanPolygon;

        if (upperTierPolygon != null && upperTierHeight > 0f)
        {
            AppendExtrusion(upperTierPolygon, currentRoofY, upperTierHeight, 11f, 3.0f, vertices, uvs, wallTriangles, roofTriangles);
            currentRoofY += upperTierHeight;
            topPolygon = upperTierPolygon;
        }

        if (crownPolygon != null && crownHeight > 0f)
        {
            AppendExtrusion(crownPolygon, currentRoofY, crownHeight, 8f, 2.6f, vertices, uvs, wallTriangles, roofTriangles);
            currentRoofY += crownHeight;
            topPolygon = crownPolygon;
        }

        AppendRooftopPenthouse(topPolygon, currentRoofY, safeHeight, vertices, uvs, wallTriangles, roofTriangles);

        Mesh mesh = new Mesh { name = "ExtrudedBuildingMesh" };
        mesh.indexFormat = vertices.Count > 65000
            ? UnityEngine.Rendering.IndexFormat.UInt32
            : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(wallTriangles, 0, true);
        mesh.SetTriangles(roofTriangles, 1, true);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AppendExtrusion(
        List<Vector2> polygon,
        float baseY,
        float height,
        float wallTileWidth,
        float wallTileHeight,
        List<Vector3> vertices,
        List<Vector2> uvs,
        List<int> wallTriangles,
        List<int> roofTriangles)
    {
        if (polygon == null || polygon.Count < 3 || height <= 0f)
        {
            return;
        }

        List<Vector2> cleanPolygon = EnsureCounterClockwise(new List<Vector2>(polygon));
        List<int> topTriangles = TriangulatePolygon(cleanPolygon);
        int polygonStartIndex = vertices.Count;

        float minX = float.MaxValue;
        float maxX = float.MinValue;
        float minY = float.MaxValue;
        float maxY = float.MinValue;

        for (int i = 0; i < cleanPolygon.Count; i++)
        {
            Vector2 point = cleanPolygon[i];
            minX = Mathf.Min(minX, point.x);
            maxX = Mathf.Max(maxX, point.x);
            minY = Mathf.Min(minY, point.y);
            maxY = Mathf.Max(maxY, point.y);
        }

        float width = Mathf.Max(1f, maxX - minX);
        float depth = Mathf.Max(1f, maxY - minY);

        for (int i = 0; i < cleanPolygon.Count; i++)
        {
            Vector2 point = cleanPolygon[i];
            float roofU = (point.x - minX) / width;
            float roofV = (point.y - minY) / depth;
            vertices.Add(new Vector3(point.x, baseY, point.y));
            vertices.Add(new Vector3(point.x, baseY + height, point.y));
            uvs.Add(new Vector2(roofU, roofV));
            uvs.Add(new Vector2(roofU, roofV));
        }

        for (int i = 0; i < topTriangles.Count; i += 3)
        {
            roofTriangles.Add(polygonStartIndex + topTriangles[i] * 2 + 1);
            roofTriangles.Add(polygonStartIndex + topTriangles[i + 1] * 2 + 1);
            roofTriangles.Add(polygonStartIndex + topTriangles[i + 2] * 2 + 1);
        }

        float accumulatedPerimeter = 0f;
        for (int i = 0; i < cleanPolygon.Count; i++)
        {
            int next = (i + 1) % cleanPolygon.Count;
            Vector2 currentPoint = cleanPolygon[i];
            Vector2 nextPoint = cleanPolygon[next];
            float segmentLength = Vector2.Distance(currentPoint, nextPoint);
            float u0 = accumulatedPerimeter / Mathf.Max(1f, wallTileWidth);
            float u1 = (accumulatedPerimeter + segmentLength) / Mathf.Max(1f, wallTileWidth);
            float v1 = height / Mathf.Max(1f, wallTileHeight);
            accumulatedPerimeter += segmentLength;

            int wallVertexStart = vertices.Count;
            vertices.Add(new Vector3(currentPoint.x, baseY, currentPoint.y));
            vertices.Add(new Vector3(nextPoint.x, baseY, nextPoint.y));
            vertices.Add(new Vector3(currentPoint.x, baseY + height, currentPoint.y));
            vertices.Add(new Vector3(nextPoint.x, baseY + height, nextPoint.y));

            uvs.Add(new Vector2(u0, 0f));
            uvs.Add(new Vector2(u1, 0f));
            uvs.Add(new Vector2(u0, v1));
            uvs.Add(new Vector2(u1, v1));

            wallTriangles.Add(wallVertexStart + 0);
            wallTriangles.Add(wallVertexStart + 2);
            wallTriangles.Add(wallVertexStart + 1);

            wallTriangles.Add(wallVertexStart + 1);
            wallTriangles.Add(wallVertexStart + 2);
            wallTriangles.Add(wallVertexStart + 3);
        }
    }

    private static void AppendRooftopPenthouse(
        List<Vector2> polygon,
        float roofBaseY,
        float buildingHeight,
        List<Vector3> vertices,
        List<Vector2> uvs,
        List<int> wallTriangles,
        List<int> roofTriangles)
    {
        if (polygon == null || polygon.Count < 3 || buildingHeight < 10f)
        {
            return;
        }

        GetBounds(polygon, out float minX, out float maxX, out float minY, out float maxY);
        float width = maxX - minX;
        float depth = maxY - minY;

        if (width < 10f || depth < 10f)
        {
            return;
        }

        float boxWidth = Mathf.Clamp(width * 0.35f, 6f, width * 0.62f);
        float boxDepth = Mathf.Clamp(depth * 0.35f, 6f, depth * 0.62f);
        float height = Mathf.Clamp(buildingHeight * 0.05f, 1.8f, 6f);
        Vector2 center = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);

        List<Vector2> penthousePolygon = new List<Vector2>
        {
            new Vector2(center.x - boxWidth * 0.5f, center.y - boxDepth * 0.5f),
            new Vector2(center.x + boxWidth * 0.5f, center.y - boxDepth * 0.5f),
            new Vector2(center.x + boxWidth * 0.5f, center.y + boxDepth * 0.5f),
            new Vector2(center.x - boxWidth * 0.5f, center.y + boxDepth * 0.5f)
        };

        AppendExtrusion(penthousePolygon, roofBaseY, height, 6f, 2.1f, vertices, uvs, wallTriangles, roofTriangles);
    }

    private static float ComputePolygonArea(List<Vector2> polygon)
    {
        float area = 0f;

        for (int i = 0; i < polygon.Count; i++)
        {
            Vector2 current = polygon[i];
            Vector2 next = polygon[(i + 1) % polygon.Count];
            area += current.x * next.y - next.x * current.y;
        }

        return Mathf.Abs(area) * 0.5f;
    }

    private static List<Vector2> CreateInsetPolygon(List<Vector2> polygon, float scale)
    {
        if (polygon == null || polygon.Count < 3)
        {
            return null;
        }

        Vector2 centroid = Vector2.zero;
        foreach (Vector2 point in polygon)
        {
            centroid += point;
        }

        centroid /= polygon.Count;

        List<Vector2> insetPolygon = new List<Vector2>(polygon.Count);
        foreach (Vector2 point in polygon)
        {
            insetPolygon.Add(centroid + (point - centroid) * scale);
        }

        return insetPolygon;
    }

    private static bool IsValidBuildingTierPolygon(List<Vector2> sourcePolygon, List<Vector2> insetPolygon)
    {
        if (sourcePolygon == null || insetPolygon == null || insetPolygon.Count < 3)
        {
            return false;
        }

        float sourceArea = ComputePolygonArea(sourcePolygon);
        float insetArea = ComputePolygonArea(insetPolygon);

        if (sourceArea <= 0.01f)
        {
            return false;
        }

        float areaRatio = insetArea / sourceArea;
        if (areaRatio < 0.18f || areaRatio > 0.92f)
        {
            return false;
        }

        for (int i = 0; i < insetPolygon.Count; i++)
        {
            Vector2 current = insetPolygon[i];
            Vector2 next = insetPolygon[(i + 1) % insetPolygon.Count];

            if (Vector2.Distance(current, next) < 1.5f)
            {
                return false;
            }
        }

        return true;
    }

    private static void GetBounds(List<Vector2> polygon, out float minX, out float maxX, out float minY, out float maxY)
    {
        minX = float.MaxValue;
        maxX = float.MinValue;
        minY = float.MaxValue;
        maxY = float.MinValue;

        for (int i = 0; i < polygon.Count; i++)
        {
            Vector2 point = polygon[i];
            minX = Mathf.Min(minX, point.x);
            maxX = Mathf.Max(maxX, point.x);
            minY = Mathf.Min(minY, point.y);
            maxY = Mathf.Max(maxY, point.y);
        }
    }

    private static List<Vector2> ReadExteriorRing(JArray ringElement)
    {
        List<Vector2> points = new List<Vector2>();

        foreach (JToken point in ringElement)
        {
            if (point is not JArray pointArray || pointArray.Count < 2)
            {
                continue;
            }

            points.Add(new Vector2(
                pointArray[0].Value<float>(),
                pointArray[1].Value<float>()));
        }

        if (points.Count > 1 && Vector2.Distance(points[0], points[^1]) < 0.001f)
        {
            points.RemoveAt(points.Count - 1);
        }

        return points;
    }

    private static List<Vector2> EnsureCounterClockwise(List<Vector2> polygon)
    {
        float signedArea = 0f;

        for (int i = 0; i < polygon.Count; i++)
        {
            Vector2 current = polygon[i];
            Vector2 next = polygon[(i + 1) % polygon.Count];
            signedArea += (next.x - current.x) * (next.y + current.y);
        }

        if (signedArea > 0f)
        {
            polygon.Reverse();
        }

        return polygon;
    }

    private static List<int> TriangulatePolygon(List<Vector2> polygon)
    {
        List<int> indices = new List<int>();
        List<int> remaining = new List<int>();

        for (int i = 0; i < polygon.Count; i++)
        {
            remaining.Add(i);
        }

        int guard = 0;

        while (remaining.Count > 2 && guard++ < 10000)
        {
            bool earFound = false;

            for (int i = 0; i < remaining.Count; i++)
            {
                int previous = remaining[(i - 1 + remaining.Count) % remaining.Count];
                int current = remaining[i];
                int next = remaining[(i + 1) % remaining.Count];

                Vector2 a = polygon[previous];
                Vector2 b = polygon[current];
                Vector2 c = polygon[next];

                if (Cross(b - a, c - b) <= 0f)
                {
                    continue;
                }

                bool containsOtherPoint = false;

                for (int j = 0; j < remaining.Count; j++)
                {
                    int testIndex = remaining[j];

                    if (testIndex == previous || testIndex == current || testIndex == next)
                    {
                        continue;
                    }

                    if (PointInTriangle(polygon[testIndex], a, b, c))
                    {
                        containsOtherPoint = true;
                        break;
                    }
                }

                if (containsOtherPoint)
                {
                    continue;
                }

                indices.Add(previous);
                indices.Add(current);
                indices.Add(next);
                remaining.RemoveAt(i);
                earFound = true;
                break;
            }

            if (!earFound)
            {
                break;
            }
        }

        return indices;
    }

    private static float Cross(Vector2 a, Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }

    private static bool PointInTriangle(Vector2 point, Vector2 a, Vector2 b, Vector2 c)
    {
        float area = Cross(b - a, c - a);
        float area1 = Cross(a - point, b - point);
        float area2 = Cross(b - point, c - point);
        float area3 = Cross(c - point, a - point);

        bool hasNegative = (area1 < 0f) || (area2 < 0f) || (area3 < 0f);
        bool hasPositive = (area1 > 0f) || (area2 > 0f) || (area3 > 0f);

        if (area < 0f)
        {
            return !(hasNegative && hasPositive);
        }

        return !(hasNegative && hasPositive);
    }

    private static bool IsValidTerrainResolution(int resolution)
    {
        if (resolution < 33 || resolution > 4097)
        {
            return false;
        }

        int adjusted = resolution - 1;
        return (adjusted & (adjusted - 1)) == 0;
    }

    private static T GetOrAddComponent<T>(GameObject gameObject) where T : Component
    {
        T component = gameObject.GetComponent<T>();

        if (component == null)
        {
            component = gameObject.AddComponent<T>();
        }

        return component;
    }

    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            UnityEngine.Object.DestroyImmediate(parent.GetChild(i).gameObject);
        }
    }

    private static GameObject FindOrCreateRoot(string name)
    {
        GameObject existing = GameObject.Find(name);
        return existing != null ? existing : new GameObject(name);
    }

    private static double ReadDouble(JObject element, string propertyName, double defaultValue = 0.0)
    {
        if (!element.TryGetValue(propertyName, out JToken value))
        {
            return defaultValue;
        }

        return double.TryParse(value.ToString(), out double parsedValue)
            ? parsedValue
            : defaultValue;
    }

    private static string ReadString(JObject element, string propertyName, string defaultValue = "")
    {
        if (!element.TryGetValue(propertyName, out JToken value))
        {
            return defaultValue;
        }

        return string.IsNullOrWhiteSpace(value.ToString()) ? defaultValue : value.ToString();
    }

    private static string ReadPropertyString(JObject element, string propertyName, string defaultValue)
    {
        return element.TryGetValue(propertyName, out JToken value)
            ? value.ToString()
            : defaultValue;
    }

    private static float ReadPropertyFloat(JObject element, string propertyName, float defaultValue)
    {
        if (!element.TryGetValue(propertyName, out JToken value))
        {
            return defaultValue;
        }

        if (float.TryParse(value.ToString(), out float parsedValue))
        {
            return parsedValue;
        }

        return defaultValue;
    }

    private struct DowntownSceneMetadata
    {
        public double originEasting;
        public double originNorthing;
        public float widthMeters;
        public float heightMeters;
        public float sceneZeroLevelMeters;
        public float minElevationMeters;
        public float maxElevationMeters;
        public string orthophotoRelativePath;
        public string heightmapRelativePath;
        public string buildingsRelativePath;
        public string floodplainRelativePath;
    }
}
