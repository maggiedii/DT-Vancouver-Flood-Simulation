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

    private float lastWaterLevel = -1f;

    private void Start()
    {
        // Stop early if the scene objects were not connected correctly.
        if (waterTransform == null || waterHeightSlider == null || waterLevelLabel == null || floodWarningLabel == null)
        {
            Debug.LogError("Please assign Water, Slider, Flood Level Label, and Flood Warning Label in the Inspector.");
            enabled = false;
            return;
        }

        waterHeightSlider.minValue = 0f;
        waterHeightSlider.maxValue = maxWaterLevelMeters;
        waterHeightSlider.wholeNumbers = false;
        waterHeightSlider.value = 0f;

        waterHeightSlider.onValueChanged.AddListener(UpdateWaterLevel);

        UpdateWaterLevel(0f);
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
        if (!enabled || waterHeightSlider == null)
        {
            return;
        }

        // Simple beginner-friendly fallback:
        // keep the water synced even if the UI event does not fire.
        if (!Mathf.Approximately(lastWaterLevel, waterHeightSlider.value))
        {
            UpdateWaterLevel(waterHeightSlider.value);
        }
    }

    public void UpdateWaterLevel(float waterLevelMeters)
    {
        lastWaterLevel = waterLevelMeters;

        Vector3 currentPosition = waterTransform.position;

        waterTransform.position = new Vector3(
            currentPosition.x,
            baseWaterHeight + waterLevelMeters,
            currentPosition.z
        );

        waterLevelLabel.text = "Flood Level: " + waterLevelMeters.ToString("F2") + " m";

        floodWarningLabel.text = "Flood Risk High";
        floodWarningLabel.gameObject.SetActive(waterLevelMeters >= warningHeight);
    }
}
