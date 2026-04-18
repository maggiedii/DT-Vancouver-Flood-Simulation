using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WaterLevelController : MonoBehaviour
{
    // Drag the Water object here in the Inspector.
    public Transform waterTransform;

    // Drag the UI Slider here in the Inspector.
    public Slider waterHeightSlider;

    // Drag the flood level text here in the Inspector.
    public TMP_Text waterLevelLabel;

    // Drag the warning text here in the Inspector.
    public TMP_Text floodWarningLabel;

    // This is the Water object's starting height in the scene.
    public float baseWaterHeight = 0.05f;

    // This is the highest level the slider can reach.
    public float maxWaterLevelMeters = 3f;

    // Show the warning when the slider reaches this height.
    public float warningHeight = 1.5f;

    // Turn this on when the slider should show real-world levels such as CGVD28.
    public bool useAbsoluteWaterLevels = false;

    // This is the lowest displayed water level when using real-world values.
    public float minimumDisplayedWaterLevel = 0f;

    // This controls how much the water plane rises in the Unity scene for each meter displayed.
    public float sceneRisePerDisplayedMeter = 1f;

    // This controls how quickly the water settles to a new slider level.
    public float waterLevelChangeSpeedMetersPerSecond = 1.5f;

    // These values control the label shown in the UI.
    public string waterLevelPrefix = "Flood Level";
    public string waterLevelUnits = "m";
    public string waterLevelDatumLabel = "";

    // Customize the warning text without changing code.
    public string warningMessage = "Flood Risk High";

    private float currentDisplayedWaterLevel = -1f;
    private float targetDisplayedWaterLevel = -1f;
    private bool hasInitializedWaterLevel;

    // Other scene systems can read the current displayed flood level from this property.
    public float CurrentDisplayedWaterLevel => currentDisplayedWaterLevel;

    private void Start()
    {
        // Stop early if the scene objects were not connected correctly.
        if (waterTransform == null || waterHeightSlider == null || waterLevelLabel == null || floodWarningLabel == null)
        {
            Debug.LogError("Please assign Water, Slider, Flood Level Label, and Flood Warning Label in the Inspector.");
            enabled = false;
            return;
        }

        waterHeightSlider.minValue = useAbsoluteWaterLevels ? minimumDisplayedWaterLevel : 0f;
        waterHeightSlider.maxValue = maxWaterLevelMeters;
        waterHeightSlider.wholeNumbers = false;
        waterHeightSlider.value = waterHeightSlider.minValue;

        waterHeightSlider.onValueChanged.AddListener(UpdateWaterLevel);

        currentDisplayedWaterLevel = waterHeightSlider.value;
        targetDisplayedWaterLevel = waterHeightSlider.value;
        hasInitializedWaterLevel = true;
        ApplyCurrentWaterLevel();
    }

    private void OnDestroy()
    {
        if (waterHeightSlider != null)
        {
            waterHeightSlider.onValueChanged.RemoveListener(UpdateWaterLevel);
        }
    }

    private void Update()
    {
        if (!enabled || waterHeightSlider == null || !hasInitializedWaterLevel)
        {
            return;
        }

        // Simple beginner-friendly fallback:
        // keep the target synced even if the UI event does not fire.
        if (!Mathf.Approximately(targetDisplayedWaterLevel, waterHeightSlider.value))
        {
            UpdateWaterLevel(waterHeightSlider.value);
        }

        float step = Mathf.Max(0f, waterLevelChangeSpeedMetersPerSecond) * Time.unscaledDeltaTime;
        float nextWaterLevel = step <= 0f
            ? targetDisplayedWaterLevel
            : Mathf.MoveTowards(currentDisplayedWaterLevel, targetDisplayedWaterLevel, step);

        if (!Mathf.Approximately(nextWaterLevel, currentDisplayedWaterLevel))
        {
            currentDisplayedWaterLevel = nextWaterLevel;
            ApplyCurrentWaterLevel();
        }
    }

    public void UpdateWaterLevel(float waterLevelMeters)
    {
        targetDisplayedWaterLevel = waterLevelMeters;

        if (!hasInitializedWaterLevel)
        {
            currentDisplayedWaterLevel = waterLevelMeters;
            hasInitializedWaterLevel = true;
            ApplyCurrentWaterLevel();
        }
    }

    private void ApplyCurrentWaterLevel()
    {
        float displayedWaterLevel = currentDisplayedWaterLevel;
        float relativeRise = useAbsoluteWaterLevels
            ? displayedWaterLevel - minimumDisplayedWaterLevel
            : displayedWaterLevel;

        Vector3 currentPosition = waterTransform.position;

        waterTransform.position = new Vector3(
            currentPosition.x,
            baseWaterHeight + (relativeRise * sceneRisePerDisplayedMeter),
            currentPosition.z
        );

        string waterLevelText = waterLevelPrefix + ": " + displayedWaterLevel.ToString("F2") + " " + waterLevelUnits;

        if (!string.IsNullOrWhiteSpace(waterLevelDatumLabel))
        {
            waterLevelText += " " + waterLevelDatumLabel;
        }

        waterLevelLabel.text = waterLevelText;

        floodWarningLabel.text = warningMessage;
        floodWarningLabel.gameObject.SetActive(displayedWaterLevel >= warningHeight);
    }
}
