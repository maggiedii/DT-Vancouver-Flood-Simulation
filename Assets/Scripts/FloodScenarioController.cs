using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FloodScenarioController : MonoBehaviour
{
    // Drag the same slider used by the water controller here.
    public Slider waterHeightSlider;

    // Drag the scenario title text here.
    public TMP_Text scenarioTitleLabel;

    // Drag the scenario description text here.
    public TMP_Text scenarioDescriptionLabel;

    // Turn this on to load the first scenario automatically.
    public bool applyDefaultScenarioOnStart = true;

    // Official-style scenario levels from the Vancouver planning context.
    public float highTideLevel = 2f;
    public float currentFloodLevel = 3f;
    public float futureFloodLevel = 4f;

    private void Start()
    {
        if (waterHeightSlider == null || scenarioTitleLabel == null || scenarioDescriptionLabel == null)
        {
            Debug.LogError("Please assign the slider and scenario labels in FloodScenarioController.");
            enabled = false;
            return;
        }

        if (applyDefaultScenarioOnStart)
        {
            ApplyHighTideScenario();
        }
    }

    public void ApplyHighTideScenario()
    {
        ApplyScenario(
            highTideLevel,
            "High Tide / King Tide Context",
            "Approximate upper-end tide context near 2.0 m CGVD28. Useful as a present-day coastal baseline."
        );
    }

    public void ApplyCurrentFloodScenario()
    {
        ApplyScenario(
            currentFloodLevel,
            "Current 1:500 Coastal Flood",
            "Represents the current 0.2% annual chance coastal stillwater planning level used in Vancouver shoreline studies."
        );
    }

    public void ApplyFutureFloodScenario()
    {
        ApplyScenario(
            futureFloodLevel,
            "2100 1:500 Coastal Flood (+1.0 m SLR)",
            "Represents the current 1:500 coastal flood scenario with 1.0 m of sea-level rise added for the City of Vancouver's 2100 planning context."
        );
    }

    private void ApplyScenario(float waterLevel, string title, string description)
    {
        waterHeightSlider.value = waterLevel;
        scenarioTitleLabel.text = title;
        scenarioDescriptionLabel.text = description;
    }
}
