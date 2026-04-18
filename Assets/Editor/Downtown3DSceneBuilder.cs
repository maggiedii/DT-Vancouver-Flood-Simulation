using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Downtown3DSceneBuilder
{
    private const string SourceScenePath = "Assets/Scenes/VancouverFlood_GIS.unity";
    private const string DowntownScenePath = "Assets/Scenes/VancouverFlood_Downtown3D.unity";
    private const string GisMaterialFolder = "Assets/GIS/Materials";
    private static readonly Vector3 DowntownCameraPosition = new Vector3(-900f, 720f, -1220f);
    private static readonly Vector3 DowntownCameraTarget = new Vector3(180f, 80f, 140f);

    [MenuItem("Tools/Flood Visualizer/Build Downtown 3D Scene")]
    public static void BuildDowntown3DScene()
    {
        EnsureAssetFolder("Assets", "GIS");
        EnsureAssetFolder("Assets/GIS", "Materials");
        EnsureAssetFolder("Assets/GIS", "Textures");
        EnsureAssetFolder("Assets/GIS", "Meshes");

        EnsureMaterialAsset("DowntownGround", new Color(0.26f, 0.30f, 0.25f, 1f));
        EnsureMaterialAsset("DowntownBuildings", new Color(0.82f, 0.84f, 0.86f, 1f));
        EnsureMaterialAsset("DowntownFloodplain", new Color(0.97f, 0.57f, 0.20f, 0.35f), true);

        Scene scene = EditorSceneManager.OpenScene(SourceScenePath, OpenSceneMode.Single);

        RenameSceneRoot();
        RemoveArcGISObjects();
        ConfigureMainCamera();
        ConfigureLighting();
        ConfigureTerrainAndWater();
        ConfigureSceneRoots();
        ConfigureCanvas();

        EditorSceneManager.SaveScene(scene, DowntownScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("Built downtown 3D scene at " + DowntownScenePath);
    }

    [MenuItem("Tools/Flood Visualizer/Rebuild Downtown 3D Presentation")]
    public static void RebuildDowntown3DPresentation()
    {
        BuildDowntown3DScene();
        Downtown3DDataImporter.ImportDowntown3DData();
        FrameDowntown3DCamera();

        Debug.Log("Rebuilt downtown 3D presentation scene with refreshed terrain, water, buildings, and camera.");
    }

    [MenuItem("Tools/Flood Visualizer/Frame Downtown 3D Camera")]
    public static void FrameDowntown3DCamera()
    {
        Scene scene = EditorSceneManager.OpenScene(DowntownScenePath, OpenSceneMode.Single);
        ConfigureMainCamera();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("Updated downtown 3D camera framing in " + DowntownScenePath);
    }

    private static void EnsureAssetFolder(string parentFolder, string folderName)
    {
        string fullPath = parentFolder + "/" + folderName;

        if (!AssetDatabase.IsValidFolder(fullPath))
        {
            AssetDatabase.CreateFolder(parentFolder, folderName);
        }
    }

    private static Material EnsureMaterialAsset(string materialName, Color baseColor, bool transparent = false)
    {
        string assetPath = GisMaterialFolder + "/" + materialName + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);

        if (material != null)
        {
            return material;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        material = new Material(shader);
        material.name = materialName;

        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", baseColor);
        }

        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", baseColor);
        }

        if (transparent)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_AlphaClip", 0f);
            material.SetFloat("_SrcBlend", 5f);
            material.SetFloat("_DstBlend", 10f);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        AssetDatabase.CreateAsset(material, assetPath);
        return material;
    }

    private static void RenameSceneRoot()
    {
        GameObject existingRoot = GameObject.Find("VancouverFlood_GIS");

        if (existingRoot != null)
        {
            existingRoot.name = "VancouverFlood_Downtown3D";
        }
    }

    private static void RemoveArcGISObjects()
    {
        GameObject arcGISMap = GameObject.Find("ArcGISMap");

        if (arcGISMap != null)
        {
            Object.DestroyImmediate(arcGISMap);
        }

        GameObject gisPlaceholderRoot = GameObject.Find("DowntownVancouverGIS");

        if (gisPlaceholderRoot != null)
        {
            Object.DestroyImmediate(gisPlaceholderRoot);
        }
    }

    private static void ConfigureMainCamera()
    {
        GameObject mainCameraObject = GameObject.Find("Main Camera");

        if (mainCameraObject == null)
        {
            mainCameraObject = new GameObject("Main Camera");
            mainCameraObject.AddComponent<Camera>();
        }

        mainCameraObject.SetActive(true);
        mainCameraObject.tag = "MainCamera";
        mainCameraObject.transform.position = DowntownCameraPosition;
        mainCameraObject.transform.rotation = Quaternion.LookRotation(DowntownCameraTarget - DowntownCameraPosition, Vector3.up);

        Camera camera = GetOrAddComponent<Camera>(mainCameraObject);
        camera.fieldOfView = 48f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.16f, 0.24f, 0.39f, 1f);
        camera.farClipPlane = 2500f;
    }

    private static void ConfigureLighting()
    {
        GameObject lightObject = GameObject.Find("Directional Light");

        if (lightObject == null)
        {
            lightObject = new GameObject("Directional Light");
            lightObject.AddComponent<Light>();
        }

        lightObject.transform.rotation = Quaternion.Euler(50f, -28f, 0f);

        Light light = GetOrAddComponent<Light>(lightObject);
        light.type = LightType.Directional;
        light.intensity = 1.35f;
    }

    private static void ConfigureTerrainAndWater()
    {
        GameObject terrainRoot = FindOrCreateRoot("DowntownTerrainRoot");
        GameObject buildingsRoot = FindOrCreateRoot("DowntownBuildingsRoot");
        GameObject floodplainRoot = FindOrCreateRoot("DowntownFloodplainRoot");
        GameObject landmarkRoot = GameObject.Find("VancouverLandmarks");

        if (landmarkRoot == null)
        {
            landmarkRoot = FindOrCreateRoot("LandmarkOverrides");
        }
        else
        {
            landmarkRoot.name = "LandmarkOverrides";
        }

        terrainRoot.transform.position = Vector3.zero;
        buildingsRoot.transform.position = Vector3.zero;
        floodplainRoot.transform.position = Vector3.zero;

        GameObject oldGround = GameObject.Find("Ground");
        if (oldGround != null)
        {
            oldGround.SetActive(false);
        }

        GameObject water = GameObject.Find("Water");
        if (water == null)
        {
            water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "Water";
        }

        water.SetActive(true);
        water.transform.position = new Vector3(0f, 0.05f, 0f);
        water.transform.rotation = Quaternion.identity;
        water.transform.localScale = new Vector3(1200f, 1f, 1200f);

        Material waterMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/WaterMaterial.mat");
        MeshRenderer waterRenderer = GetOrAddComponent<MeshRenderer>(water);
        if (waterMaterial != null)
        {
            waterRenderer.sharedMaterial = waterMaterial;
        }

        FlowingWaterSurface flowingWaterSurface = water.GetComponent<FlowingWaterSurface>();
        if (flowingWaterSurface != null)
        {
            flowingWaterSurface.animateVertexWaves = false;
            flowingWaterSurface.baseTextureScrollSpeed = 0.01f;
            flowingWaterSurface.normalTextureScrollSpeed = 0.025f;
        }

        GameObject groundPlane = GameObject.Find("DowntownGroundPlane");
        if (groundPlane == null)
        {
            groundPlane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            groundPlane.name = "DowntownGroundPlane";
            groundPlane.transform.SetParent(terrainRoot.transform, false);
        }

        groundPlane.transform.position = Vector3.zero;
        groundPlane.transform.rotation = Quaternion.identity;
        groundPlane.transform.localScale = new Vector3(1200f, 1f, 1200f);

        Material groundMaterial = AssetDatabase.LoadAssetAtPath<Material>(GisMaterialFolder + "/DowntownGround.mat");
        MeshRenderer groundRenderer = GetOrAddComponent<MeshRenderer>(groundPlane);
        if (groundMaterial != null)
        {
            groundRenderer.sharedMaterial = groundMaterial;
        }
    }

    private static void ConfigureSceneRoots()
    {
        FindOrCreateRoot("DowntownTerrainRoot");
        GameObject buildingsRoot = FindOrCreateRoot("DowntownBuildingsRoot");
        FindOrCreateRoot("DowntownFloodplainRoot");
        FindOrCreateRoot("LandmarkOverrides");

        FloodedBuildingVisualizer visualizer = GetOrAddComponent<FloodedBuildingVisualizer>(buildingsRoot);
        visualizer.refreshIntervalSeconds = 0.15f;
        visualizer.floodedTint = new Color(0.87f, 0.27f, 0.20f, 1f);
    }

    private static void ConfigureCanvas()
    {
        GameObject canvasObject = GameObject.Find("Canvas");

        if (canvasObject == null)
        {
            Debug.LogError("Canvas not found in the source scene.");
            return;
        }

        WaterLevelController waterController = canvasObject.GetComponent<WaterLevelController>();
        FloodScenarioController scenarioController = Object.FindFirstObjectByType<FloodScenarioController>(FindObjectsInactive.Include);
        Slider slider = FindSlider("WaterHeightSlider");
        TMP_Text scenarioTitle = FindTMPText("ScenarioTitleLabel");
        TMP_Text scenarioDescription = FindTMPText("ScenarioDescriptionLabel");

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();

        TMP_Text titleLabel = FindTMPText("ProjectTitleLabel");
        if (titleLabel != null)
        {
            titleLabel.text = "Downtown Vancouver 3D Flood Simulator";
            titleLabel.rectTransform.anchoredPosition = new Vector2(0f, -34f);
        }

        TMP_Text instructionLabel = FindTMPText("InstructionLabel");
        if (instructionLabel != null)
        {
            instructionLabel.text = "Official City scenarios with local downtown 3D block buildings and shoreline flood impact.";
            instructionLabel.rectTransform.anchoredPosition = new Vector2(0f, -72f);
        }

        TMP_Text floodedCountLabel = FindOrCreateLabel(
            canvasRect,
            "FloodedBuildingCountLabel",
            "Flooded buildings: 0 / 0",
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(-30f, -40f),
            new Vector2(460f, 44f),
            24f,
            FontStyles.Bold,
            TextAlignmentOptions.TopRight,
            new Color(0.98f, 0.98f, 0.98f, 1f)
        );

        TMP_Text importHintLabel = FindOrCreateLabel(
            canvasRect,
            "ImportHintLabel",
            "Run Tools > Flood Visualizer > Import Downtown 3D Data after exporting processed QGIS files.",
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0f, 22f),
            new Vector2(900f, 34f),
            18f,
            FontStyles.Italic,
            TextAlignmentOptions.Center,
            new Color(0.86f, 0.90f, 0.96f, 0.95f)
        );

        GameObject togglePanel = FindOrCreatePanel(
            canvasRect,
            "FloodplainTogglePanel",
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(-30f, 72f),
            new Vector2(280f, 48f),
            new Color(0.05f, 0.10f, 0.18f, 0.74f)
        );

        Toggle toggle = FindOrCreateToggle(togglePanel.GetComponent<RectTransform>(), "FloodplainToggle", "Show floodplain");
        GameObject floodplainRoot = FindOrCreateRoot("DowntownFloodplainRoot");
        SceneRootVisibilityToggle visibilityToggle = GetOrAddComponent<SceneRootVisibilityToggle>(toggle.gameObject);
        visibilityToggle.targetRoot = floodplainRoot;
        toggle.isOn = floodplainRoot.activeSelf;
        toggle.onValueChanged = new Toggle.ToggleEvent();
        UnityEventTools.AddPersistentListener(toggle.onValueChanged, visibilityToggle.SetVisible);

        if (waterController != null)
        {
            GameObject water = GameObject.Find("Water");
            if (water != null)
            {
                waterController.waterTransform = water.transform;
            }

            waterController.useAbsoluteWaterLevels = true;
            waterController.minimumDisplayedWaterLevel = 2f;
            waterController.maxWaterLevelMeters = 4f;
            waterController.warningHeight = 3f;
            waterController.baseWaterHeight = 0.05f;
            waterController.sceneRisePerDisplayedMeter = 1f;
            waterController.waterLevelPrefix = "Water Level";
            waterController.waterLevelUnits = "m";
            waterController.waterLevelDatumLabel = "CGVD28";
        }

        GameObject buildingsRoot = FindOrCreateRoot("DowntownBuildingsRoot");
        FloodedBuildingVisualizer visualizer = GetOrAddComponent<FloodedBuildingVisualizer>(buildingsRoot);
        visualizer.waterLevelController = waterController;
        visualizer.floodedBuildingCountLabel = floodedCountLabel;

        if (scenarioController != null)
        {
            scenarioController.waterHeightSlider = slider;
            scenarioController.scenarioTitleLabel = scenarioTitle;
            scenarioController.scenarioDescriptionLabel = scenarioDescription;
        }
    }

    private static TMP_Text FindTMPText(string name)
    {
        GameObject target = GameObject.Find(name);
        return target != null ? target.GetComponent<TMP_Text>() : null;
    }

    private static Slider FindSlider(string name)
    {
        GameObject target = GameObject.Find(name);
        return target != null ? target.GetComponent<Slider>() : null;
    }

    private static GameObject FindOrCreateRoot(string name)
    {
        GameObject existing = GameObject.Find(name);

        if (existing != null)
        {
            return existing;
        }

        return new GameObject(name);
    }

    private static GameObject FindOrCreateChild(Transform parent, string name)
    {
        Transform existing = parent.Find(name);

        if (existing != null)
        {
            return existing.gameObject;
        }

        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        return child;
    }

    private static GameObject FindOrCreatePanel(
        RectTransform parent,
        string name,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPosition,
        Vector2 sizeDelta,
        Color imageColor
    )
    {
        GameObject panel = FindOrCreateChild(parent, name);
        RectTransform rectTransform = GetOrAddComponent<RectTransform>(panel);
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.pivot = pivot;
        rectTransform.anchoredPosition = anchoredPosition;
        rectTransform.sizeDelta = sizeDelta;

        Image image = GetOrAddComponent<Image>(panel);
        image.color = imageColor;

        return panel;
    }

    private static TMP_Text FindOrCreateLabel(
        RectTransform parent,
        string name,
        string text,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPosition,
        Vector2 sizeDelta,
        float fontSize,
        FontStyles fontStyle,
        TextAlignmentOptions alignment,
        Color textColor
    )
    {
        GameObject labelObject = FindOrCreateChild(parent, name);
        RectTransform rectTransform = GetOrAddComponent<RectTransform>(labelObject);
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.pivot = pivot;
        rectTransform.anchoredPosition = anchoredPosition;
        rectTransform.sizeDelta = sizeDelta;

        TMP_Text label = GetOrAddComponent<TextMeshProUGUI>(labelObject);
        label.text = text;
        label.fontSize = fontSize;
        label.fontStyle = fontStyle;
        label.alignment = alignment;
        label.color = textColor;
        label.enableWordWrapping = true;

        return label;
    }

    private static Toggle FindOrCreateToggle(RectTransform parent, string name, string labelText)
    {
        GameObject toggleObject = FindOrCreateChild(parent, name);
        RectTransform rectTransform = GetOrAddComponent<RectTransform>(toggleObject);
        rectTransform.anchorMin = new Vector2(0f, 0f);
        rectTransform.anchorMax = new Vector2(1f, 1f);
        rectTransform.offsetMin = new Vector2(16f, 8f);
        rectTransform.offsetMax = new Vector2(-16f, -8f);

        Toggle toggle = GetOrAddComponent<Toggle>(toggleObject);
        toggle.transition = Selectable.Transition.None;

        GameObject background = FindOrCreateChild(toggleObject.transform, "Background");
        RectTransform backgroundRect = GetOrAddComponent<RectTransform>(background);
        backgroundRect.anchorMin = new Vector2(0f, 0.5f);
        backgroundRect.anchorMax = new Vector2(0f, 0.5f);
        backgroundRect.pivot = new Vector2(0f, 0.5f);
        backgroundRect.anchoredPosition = new Vector2(12f, 0f);
        backgroundRect.sizeDelta = new Vector2(24f, 24f);

        Image backgroundImage = GetOrAddComponent<Image>(background);
        backgroundImage.color = new Color(0.85f, 0.89f, 0.96f, 0.95f);

        GameObject checkmark = FindOrCreateChild(background.transform, "Checkmark");
        RectTransform checkmarkRect = GetOrAddComponent<RectTransform>(checkmark);
        checkmarkRect.anchorMin = Vector2.zero;
        checkmarkRect.anchorMax = Vector2.one;
        checkmarkRect.offsetMin = new Vector2(4f, 4f);
        checkmarkRect.offsetMax = new Vector2(-4f, -4f);

        Image checkmarkImage = GetOrAddComponent<Image>(checkmark);
        checkmarkImage.color = new Color(0.14f, 0.44f, 0.76f, 1f);

        GameObject label = FindOrCreateChild(toggleObject.transform, "Label");
        RectTransform labelRect = GetOrAddComponent<RectTransform>(label);
        labelRect.anchorMin = new Vector2(0f, 0f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.offsetMin = new Vector2(48f, 0f);
        labelRect.offsetMax = new Vector2(-8f, 0f);

        TMP_Text labelTextComponent = GetOrAddComponent<TextMeshProUGUI>(label);
        labelTextComponent.text = labelText;
        labelTextComponent.fontSize = 19f;
        labelTextComponent.alignment = TextAlignmentOptions.MidlineLeft;
        labelTextComponent.color = Color.white;

        toggle.targetGraphic = backgroundImage;
        toggle.graphic = checkmarkImage;

        return toggle;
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
}
