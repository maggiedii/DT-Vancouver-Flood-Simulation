using Esri.ArcGISMapsSDK.Components;
using Esri.ArcGISMapsSDK.Utils;
using Esri.ArcGISMapsSDK.Utils.GeoCoord;
using Esri.GameEngine.Elevation;
using Esri.GameEngine.Extent;
using Esri.GameEngine.Geometry;
using Esri.GameEngine.Map;
using UnityEngine;
using UnityEngine.SceneManagement;

// Builds a simple downtown Vancouver ArcGIS map at runtime.
// This keeps the setup reliable even if the scene objects get out of sync.
public class VancouverArcGISBootstrapper : MonoBehaviour
{
    [Header("Downtown Vancouver Center")]
    public double longitude = -123.116;
    public double latitude = 49.286;
    public double groundAltitude = 0.0;

    [Header("Camera View")]
    public double cameraAltitude = 4200.0;
    public double cameraHeading = 35.0;
    public double cameraPitch = -80.0;
    public double cameraRoll = 0.0;

    [Header("Map Size")]
    public double extentWidthMeters = 12000.0;
    public double extentHeightMeters = 12000.0;

    private const string TerrainServiceUrl =
        "https://elevation3d.arcgis.com/arcgis/rest/services/WorldElevation3D/Terrain3D/ImageServer";

    private ArcGISMapComponent mapComponent;
    private bool hasBootstrapped;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootstrapActiveScene()
    {
        if (SceneManager.GetActiveScene().name != "VancouverFlood_GIS")
        {
            return;
        }

        var mapObject = GameObject.Find("ArcGISMap");

        if (mapObject == null)
        {
            mapObject = new GameObject("ArcGISMap");
        }

        var bootstrapper = mapObject.GetComponent<VancouverArcGISBootstrapper>();

        if (bootstrapper == null)
        {
            bootstrapper = mapObject.AddComponent<VancouverArcGISBootstrapper>();
        }
    }

    private void Start()
    {
        RunBootstrap();
    }

    private void RunBootstrap()
    {
        if (hasBootstrapped)
        {
            return;
        }

        if (SceneManager.GetActiveScene().name != "VancouverFlood_GIS")
        {
            return;
        }

        hasBootstrapped = true;

        HideOldPlaceholders();
        SetupMapComponent();
        SetupCamera();
        CreateArcGISMap();
    }

    private void HideOldPlaceholders()
    {
        HideIfFound("Main Camera");
        HideIfFound("Ground");
        HideIfFound("Water");
        HideIfFound("VancouverLandmarks");
        HideIfFound("DowntownVancouverGIS");
    }

    private void HideIfFound(string objectName)
    {
        var target = GameObject.Find(objectName);

        if (target != null && target != gameObject)
        {
            target.SetActive(false);
        }
    }

    private void SetupMapComponent()
    {
        mapComponent = GetComponent<ArcGISMapComponent>();

        if (mapComponent == null)
        {
            mapComponent = gameObject.AddComponent<ArcGISMapComponent>();
        }

        mapComponent.MapType = ArcGISMapType.Local;
        mapComponent.EnableExtent = true;
        mapComponent.OriginPosition = CreatePoint(groundAltitude);
    }

    private void SetupCamera()
    {
        var arcGISCamera = GetComponentInChildren<ArcGISCameraComponent>(true);

        if (arcGISCamera == null)
        {
            var cameraObject = new GameObject("ArcGISCamera");
            cameraObject.transform.SetParent(transform, false);
            cameraObject.AddComponent<Camera>();
            arcGISCamera = cameraObject.AddComponent<ArcGISCameraComponent>();
        }

        var unityCamera = arcGISCamera.GetComponent<Camera>();

        if (unityCamera == null)
        {
            unityCamera = arcGISCamera.gameObject.AddComponent<Camera>();
        }

        arcGISCamera.transform.SetParent(transform, false);
        arcGISCamera.gameObject.tag = "MainCamera";
        arcGISCamera.gameObject.SetActive(true);

        if (arcGISCamera.GetComponent<ArcGISRebaseComponent>() == null)
        {
            arcGISCamera.gameObject.AddComponent<ArcGISRebaseComponent>();
        }

        var location = arcGISCamera.GetComponent<ArcGISLocationComponent>();

        if (location == null)
        {
            location = arcGISCamera.gameObject.AddComponent<ArcGISLocationComponent>();
        }

        location.Position = CreatePoint(cameraAltitude);
        location.Rotation = new ArcGISRotation(cameraHeading, cameraPitch, cameraRoll);
    }

    private void CreateArcGISMap()
    {
        var apiKey = ArcGISProjectSettingsAsset.Instance?.APIKey ?? "";

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            Debug.LogError("ArcGIS API key is missing. Open Tools > ArcGIS Maps SDK > Project Settings and paste your key.");
            return;
        }

        var map = new ArcGISMap(ArcGISMapType.Local)
        {
            Basemap = new ArcGISBasemap(ArcGISBasemapStyle.ArcGISImagery, apiKey),
            Elevation = new ArcGISMapElevation(
                new ArcGISImageElevationSource(TerrainServiceUrl, "Terrain 3D", apiKey))
            {
                ExaggerationFactor = 1.0f
            }
        };

        var extentCenter = CreatePoint(groundAltitude);
        map.ClippingArea = new ArcGISExtentRectangle(extentCenter, extentWidthMeters, extentHeightMeters);
        mapComponent.View.Map = map;
    }

    private ArcGISPoint CreatePoint(double altitude)
    {
        return new ArcGISPoint(longitude, latitude, altitude, ArcGISSpatialReference.WGS84());
    }
}
