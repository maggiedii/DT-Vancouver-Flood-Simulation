using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VancouverGISSceneBuilder
{
    private const string Phase1ScenePath = "Assets/Scenes/VancouverFlood_Phase1.unity";
    private const string GisScenePath = "Assets/Scenes/VancouverFlood_GIS.unity";

    [MenuItem("Tools/Flood Visualizer/Build GIS Scene")]
    public static void BuildGISScene()
    {
        EnsureAssetFolder("Assets", "GIS");
        EnsureAssetFolder("Assets/GIS", "Materials");
        EnsureAssetFolder("Assets/GIS", "Meshes");
        EnsureAssetFolder("Assets/GIS", "Textures");

        Scene scene = EditorSceneManager.OpenScene(Phase1ScenePath, OpenSceneMode.Single);

        RenameSceneRoot();
        ConfigureCamera();
        CreateGISPlaceholders();
        ConfigureCanvas();

        EditorSceneManager.SaveScene(scene, GisScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("Built GIS scene at " + GisScenePath);
    }

    private static void EnsureAssetFolder(string parentFolder, string folderName)
    {
        string fullPath = parentFolder + "/" + folderName;

        if (!AssetDatabase.IsValidFolder(fullPath))
        {
            AssetDatabase.CreateFolder(parentFolder, folderName);
        }
    }

    private static void RenameSceneRoot()
    {
        GameObject existingRoot = GameObject.Find("VancouverFlood_Phase1");

        if (existingRoot != null)
        {
            existingRoot.name = "VancouverFlood_GIS";
        }
    }

    private static void ConfigureCamera()
    {
        GameObject cameraObject = GameObject.Find("Main Camera");

        if (cameraObject == null)
        {
            return;
        }

        cameraObject.transform.position = new Vector3(0f, 18f, -26f);
        cameraObject.transform.rotation = Quaternion.Euler(28f, 0f, 0f);

        Camera camera = cameraObject.GetComponent<Camera>();

        if (camera != null)
        {
            camera.fieldOfView = 48f;
        }
    }

    private static void CreateGISPlaceholders()
    {
        GameObject gisRoot = FindOrCreateRoot("DowntownVancouverGIS");
        FindOrCreateChild(gisRoot.transform, "ArcGISMap (install plugin and create here)");
        FindOrCreateChild(gisRoot.transform, "OfficialFloodplainLayer");
        FindOrCreateChild(gisRoot.transform, "OfficialBuildingLayer");
        FindOrCreateChild(gisRoot.transform, "OrthophotoReference");
        FindOrCreateChild(gisRoot.transform, "DowntownLandmarkAnchors");
    }

    private static void ConfigureCanvas()
    {
        GameObject canvasObject = GameObject.Find("Canvas");

        if (canvasObject == null)
        {
            Debug.LogError("Canvas not found in the source scene.");
            return;
        }

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();

        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        TMP_Text waterLevelLabel = FindTMPText("WaterLevelLabel");
        TMP_Text floodWarningLabel = FindTMPText("FloodWarningLabel");
        Slider slider = FindSlider("WaterHeightSlider");

        if (waterLevelLabel != null)
        {
            ConfigureTopCenterLabel(
                waterLevelLabel.rectTransform,
                new Vector2(0f, -92f),
                new Vector2(720f, 60f),
                34f,
                TextAlignmentOptions.Center
            );
        }

        if (floodWarningLabel != null)
        {
            floodWarningLabel.text = "Current floodplain level reached";
            floodWarningLabel.color = new Color(0.92f, 0.24f, 0.20f, 1f);
            ConfigureTopCenterLabel(
                floodWarningLabel.rectTransform,
                new Vector2(0f, -138f),
                new Vector2(840f, 60f),
                28f,
                TextAlignmentOptions.Center
            );
        }

        if (slider != null)
        {
            RectTransform sliderRect = slider.GetComponent<RectTransform>();
            sliderRect.anchorMin = new Vector2(0.5f, 0f);
            sliderRect.anchorMax = new Vector2(0.5f, 0f);
            sliderRect.pivot = new Vector2(0.5f, 0.5f);
            sliderRect.anchoredPosition = new Vector2(0f, 88f);
            sliderRect.sizeDelta = new Vector2(620f, 30f);
        }

        TMP_Text titleLabel = FindOrCreateLabel(
            canvasRect,
            "ProjectTitleLabel",
            "Downtown Vancouver Coastal Flood Simulator",
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -40f),
            new Vector2(1100f, 64f),
            42f,
            FontStyles.Bold,
            TextAlignmentOptions.Center,
            Color.white
        );

        TMP_Text instructionLabel = FindOrCreateLabel(
            canvasRect,
            "InstructionLabel",
            "Use the slider or scenario buttons to compare official City of Vancouver coastal flood levels.",
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -72f),
            new Vector2(1320f, 48f),
            22f,
            FontStyles.Normal,
            TextAlignmentOptions.Center,
            new Color(0.90f, 0.95f, 1f, 1f)
        );

        GameObject scenarioPanel = FindOrCreatePanel(
            canvasRect,
            "ScenarioPanel",
            new Vector2(0f, 0f),
            new Vector2(0f, 0f),
            new Vector2(0f, 0f),
            new Vector2(30f, 30f),
            new Vector2(760f, 250f),
            new Color(0.05f, 0.10f, 0.18f, 0.78f)
        );

        TMP_Text scenarioTitle = FindOrCreateLabel(
            scenarioPanel.GetComponent<RectTransform>(),
            "ScenarioTitleLabel",
            "High Tide / King Tide Context",
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -26f),
            new Vector2(-36f, 40f),
            26f,
            FontStyles.Bold,
            TextAlignmentOptions.TopLeft,
            Color.white
        );

        TMP_Text scenarioDescription = FindOrCreateLabel(
            scenarioPanel.GetComponent<RectTransform>(),
            "ScenarioDescriptionLabel",
            "Approximate upper-end tide context near 2.0 m CGVD28. Useful as a present-day coastal baseline.",
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -76f),
            new Vector2(-36f, 80f),
            20f,
            FontStyles.Normal,
            TextAlignmentOptions.TopLeft,
            new Color(0.92f, 0.95f, 0.99f, 1f)
        );

        TMP_Text referenceNote = FindOrCreateLabel(
            scenarioPanel.GetComponent<RectTransform>(),
            "ReferenceNoteLabel",
            "Official scenario levels use CGVD28. 4.6 m design crest is a protection target, not a water-surface scenario.",
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0f, 20f),
            new Vector2(-36f, 36f),
            16f,
            FontStyles.Italic,
            TextAlignmentOptions.BottomLeft,
            new Color(0.86f, 0.90f, 0.96f, 1f)
        );

        GameObject buttonRow = FindOrCreateChild(scenarioPanel.transform, "ScenarioButtons");
        RectTransform buttonRowRect = GetOrAddComponent<RectTransform>(buttonRow);
        buttonRowRect.anchorMin = new Vector2(0f, 0f);
        buttonRowRect.anchorMax = new Vector2(1f, 0f);
        buttonRowRect.pivot = new Vector2(0.5f, 0f);
        buttonRowRect.anchoredPosition = new Vector2(0f, 58f);
        buttonRowRect.sizeDelta = new Vector2(-36f, 56f);

        HorizontalLayoutGroup layoutGroup = GetOrAddComponent<HorizontalLayoutGroup>(buttonRow);
        layoutGroup.spacing = 12f;
        layoutGroup.padding = new RectOffset(0, 0, 0, 0);
        layoutGroup.childAlignment = TextAnchor.LowerLeft;
        layoutGroup.childControlHeight = true;
        layoutGroup.childControlWidth = true;
        layoutGroup.childForceExpandHeight = false;
        layoutGroup.childForceExpandWidth = true;

        Button highTideButton = FindOrCreateButton(buttonRowRect, "HighTideScenarioButton", "High Tide");
        Button currentFloodButton = FindOrCreateButton(buttonRowRect, "CurrentFloodScenarioButton", "Current 1:500");
        Button futureFloodButton = FindOrCreateButton(buttonRowRect, "FutureFloodScenarioButton", "2100 +1.0 m");

        TMP_Text dataSourceLabel = FindOrCreateLabel(
            canvasRect,
            "DataSourcesLabel",
            "Sources: City of Vancouver shoreline report, designated floodplain, orthophoto 2022, LiDAR 2022.",
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(-30f, 20f),
            new Vector2(720f, 40f),
            16f,
            FontStyles.Normal,
            TextAlignmentOptions.BottomRight,
            new Color(0.86f, 0.90f, 0.96f, 0.92f)
        );

        WaterLevelController waterController = canvasObject.GetComponent<WaterLevelController>();

        if (waterController != null)
        {
            waterController.useAbsoluteWaterLevels = true;
            waterController.minimumDisplayedWaterLevel = 2f;
            waterController.maxWaterLevelMeters = 4f;
            waterController.warningHeight = 3f;
            waterController.sceneRisePerDisplayedMeter = 1f;
            waterController.waterLevelPrefix = "Water Level";
            waterController.waterLevelUnits = "m";
            waterController.waterLevelDatumLabel = "CGVD28";
            waterController.warningMessage = "Current floodplain level reached";

            if (floodWarningLabel != null)
            {
                waterController.floodWarningLabel = floodWarningLabel;
            }
        }

        FloodScenarioController scenarioController = GetOrAddComponent<FloodScenarioController>(scenarioPanel);
        scenarioController.waterHeightSlider = slider;
        scenarioController.scenarioTitleLabel = scenarioTitle;
        scenarioController.scenarioDescriptionLabel = scenarioDescription;
        scenarioController.applyDefaultScenarioOnStart = true;
        scenarioController.highTideLevel = 2f;
        scenarioController.currentFloodLevel = 3f;
        scenarioController.futureFloodLevel = 4f;

        ResetButtonEvents(highTideButton, scenarioController.ApplyHighTideScenario);
        ResetButtonEvents(currentFloodButton, scenarioController.ApplyCurrentFloodScenario);
        ResetButtonEvents(futureFloodButton, scenarioController.ApplyFutureFloodScenario);
    }

    private static void ResetButtonEvents(Button button, UnityEngine.Events.UnityAction action)
    {
        button.onClick = new Button.ButtonClickedEvent();
        UnityEventTools.AddPersistentListener(button.onClick, action);
        EditorUtility.SetDirty(button);
    }

    private static void ConfigureTopCenterLabel(
        RectTransform rectTransform,
        Vector2 anchoredPosition,
        Vector2 size,
        float fontSize,
        TextAlignmentOptions alignment
    )
    {
        rectTransform.anchorMin = new Vector2(0.5f, 1f);
        rectTransform.anchorMax = new Vector2(0.5f, 1f);
        rectTransform.pivot = new Vector2(0.5f, 1f);
        rectTransform.anchoredPosition = anchoredPosition;
        rectTransform.sizeDelta = size;

        TMP_Text text = rectTransform.GetComponent<TMP_Text>();

        if (text != null)
        {
            text.fontSize = fontSize;
            text.alignment = alignment;
        }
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

    private static Button FindOrCreateButton(RectTransform parent, string name, string label)
    {
        GameObject buttonObject = FindOrCreateChild(parent, name);
        RectTransform rectTransform = GetOrAddComponent<RectTransform>(buttonObject);
        rectTransform.sizeDelta = new Vector2(0f, 48f);

        LayoutElement layoutElement = GetOrAddComponent<LayoutElement>(buttonObject);
        layoutElement.preferredHeight = 48f;
        layoutElement.minHeight = 48f;
        layoutElement.minWidth = 180f;

        Image image = GetOrAddComponent<Image>(buttonObject);
        image.color = new Color(0.16f, 0.35f, 0.60f, 0.94f);

        Button button = GetOrAddComponent<Button>(buttonObject);

        GameObject textObject = FindOrCreateChild(buttonObject.transform, "Label");
        RectTransform textRect = GetOrAddComponent<RectTransform>(textObject);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        TMP_Text text = GetOrAddComponent<TextMeshProUGUI>(textObject);
        text.text = label;
        text.fontSize = 20f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;

        return button;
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
