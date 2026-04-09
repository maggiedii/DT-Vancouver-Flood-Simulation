using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class FloodedBuildingVisualizer : MonoBehaviour
{
    public WaterLevelController waterLevelController;
    public TMP_Text floodedBuildingCountLabel;
    public Color floodedTint = new Color(0.87f, 0.27f, 0.20f, 1f);
    public float refreshIntervalSeconds = 0.2f;

    private readonly List<FloodableBuilding> buildings = new List<FloodableBuilding>();
    private float nextRefreshTime;
    private float lastAppliedWaterLevel = float.MinValue;

    private void Start()
    {
        if (waterLevelController == null)
        {
            waterLevelController = FindFirstObjectByType<WaterLevelController>();
        }

        RebuildBuildingList();
        ApplyFloodState(forceRefresh: true);
    }

    private void Update()
    {
        if (Time.unscaledTime < nextRefreshTime)
        {
            return;
        }

        nextRefreshTime = Time.unscaledTime + refreshIntervalSeconds;
        ApplyFloodState(forceRefresh: false);
    }

    public void RebuildBuildingList()
    {
        buildings.Clear();
        GetComponentsInChildren(true, buildings);
    }

    public void ApplyFloodState(bool forceRefresh)
    {
        if (waterLevelController == null)
        {
            UpdateCountLabel(0, 0);
            return;
        }

        float waterLevel = waterLevelController.CurrentDisplayedWaterLevel;

        if (!forceRefresh && Mathf.Approximately(waterLevel, lastAppliedWaterLevel))
        {
            return;
        }

        lastAppliedWaterLevel = waterLevel;

        int floodedCount = 0;

        foreach (FloodableBuilding building in buildings)
        {
            if (building == null)
            {
                continue;
            }

            bool isFlooded = waterLevel >= building.baseWaterLevelMeters;

            if (building.SetFlooded(isFlooded, floodedTint))
            {
                floodedCount++;
            }
        }

        UpdateCountLabel(floodedCount, buildings.Count);
    }

    private void UpdateCountLabel(int floodedCount, int totalCount)
    {
        if (floodedBuildingCountLabel == null)
        {
            return;
        }

        floodedBuildingCountLabel.text = "Flooded buildings: " + floodedCount + " / " + totalCount;
    }
}
