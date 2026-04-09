using System.Collections.Generic;
using UnityEngine;

public class FloodableBuilding : MonoBehaviour
{
    public string buildingId;
    public string landmarkName;
    public float baseWaterLevelMeters;
    public float roofWaterLevelMeters;
    public Renderer[] targetRenderers;

    private readonly Dictionary<Renderer, Color> originalColors = new Dictionary<Renderer, Color>();
    private MaterialPropertyBlock propertyBlock;
    private bool isInitialized;
    private bool isFlooded;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private void Awake()
    {
        propertyBlock ??= new MaterialPropertyBlock();
        CacheRenderers();
    }

    public void CacheRenderers()
    {
        if (targetRenderers == null || targetRenderers.Length == 0)
        {
            targetRenderers = GetComponentsInChildren<Renderer>(true);
        }

        originalColors.Clear();

        foreach (Renderer renderer in targetRenderers)
        {
            if (renderer == null)
            {
                continue;
            }

            Color originalColor = Color.white;

            if (renderer.sharedMaterial != null)
            {
                if (renderer.sharedMaterial.HasProperty(BaseColorId))
                {
                    originalColor = renderer.sharedMaterial.GetColor(BaseColorId);
                }
                else if (renderer.sharedMaterial.HasProperty(ColorId))
                {
                    originalColor = renderer.sharedMaterial.GetColor(ColorId);
                }
            }

            originalColors[renderer] = originalColor;
        }

        isInitialized = true;
    }

    public bool SetFlooded(bool flooded, Color floodedColor)
    {
        if (!isInitialized)
        {
            CacheRenderers();
        }

        propertyBlock ??= new MaterialPropertyBlock();

        if (isFlooded == flooded)
        {
            return flooded;
        }

        isFlooded = flooded;

        foreach (Renderer renderer in targetRenderers)
        {
            if (renderer == null)
            {
                continue;
            }

            renderer.GetPropertyBlock(propertyBlock);

            Color targetColor = flooded
                ? floodedColor
                : originalColors.GetValueOrDefault(renderer, Color.white);

            if (renderer.sharedMaterial != null && renderer.sharedMaterial.HasProperty(BaseColorId))
            {
                propertyBlock.SetColor(BaseColorId, targetColor);
            }

            if (renderer.sharedMaterial != null && renderer.sharedMaterial.HasProperty(ColorId))
            {
                propertyBlock.SetColor(ColorId, targetColor);
            }

            renderer.SetPropertyBlock(propertyBlock);
        }

        return flooded;
    }
}
