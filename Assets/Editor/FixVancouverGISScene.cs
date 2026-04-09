using Esri.ArcGISMapsSDK.Components;
using Esri.ArcGISMapsSDK.Utils;
using Esri.ArcGISMapsSDK.Utils.GeoCoord;
using Esri.GameEngine.Geometry;
using Esri.GameEngine.Map;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FixVancouverGISScene
{
    private const string ScenePath = "Assets/Scenes/VancouverFlood_GIS.unity";

    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var mapObject = GameObject.Find("ArcGISMap");
        if (mapObject == null)
        {
            mapObject = new GameObject("ArcGISMap");
        }

        var mapComponent = mapObject.GetComponent<ArcGISMapComponent>();
        if (mapComponent == null)
        {
            mapComponent = mapObject.AddComponent<ArcGISMapComponent>();
        }

        mapComponent.APIKey = ArcGISProjectSettingsAsset.Instance?.APIKey ?? "";
        mapComponent.MapType = ArcGISMapType.Local;
        mapComponent.EnableExtent = true;
        mapComponent.OriginPosition = CreatePoint(-123.116, 49.286, 0.0);

        var bootstrapper = mapObject.GetComponent<VancouverArcGISBootstrapper>();
        if (bootstrapper == null)
        {
            bootstrapper = mapObject.AddComponent<VancouverArcGISBootstrapper>();
        }

        bootstrapper.longitude = -123.116;
        bootstrapper.latitude = 49.286;
        bootstrapper.groundAltitude = 0.0;
        bootstrapper.cameraAltitude = 3200.0;
        bootstrapper.cameraHeading = 55.0;
        bootstrapper.cameraPitch = 68.0;
        bootstrapper.cameraRoll = 0.0;
        bootstrapper.extentWidthMeters = 9000.0;
        bootstrapper.extentHeightMeters = 9000.0;

        var cameraTransform = mapObject.transform.Find("ArcGISCamera");
        GameObject cameraObject;

        if (cameraTransform == null)
        {
            cameraObject = new GameObject("ArcGISCamera");
            cameraObject.transform.SetParent(mapObject.transform, false);
        }
        else
        {
            cameraObject = cameraTransform.gameObject;
        }

        cameraObject.tag = "MainCamera";
        cameraObject.SetActive(true);

        var unityCamera = cameraObject.GetComponent<Camera>();
        if (unityCamera == null)
        {
            unityCamera = cameraObject.AddComponent<Camera>();
        }

        unityCamera.clearFlags = CameraClearFlags.SolidColor;
        unityCamera.backgroundColor = new Color(0.19215687f, 0.3019608f, 0.4745098f, 0f);
        unityCamera.fieldOfView = 60f;
        unityCamera.farClipPlane = 20000f;

        if (cameraObject.GetComponent<ArcGISCameraComponent>() == null)
        {
            cameraObject.AddComponent<ArcGISCameraComponent>();
        }

        if (cameraObject.GetComponent<ArcGISRebaseComponent>() == null)
        {
            cameraObject.AddComponent<ArcGISRebaseComponent>();
        }

        var location = cameraObject.GetComponent<ArcGISLocationComponent>();
        if (location == null)
        {
            location = cameraObject.AddComponent<ArcGISLocationComponent>();
        }

        location.Position = CreatePoint(-123.128, 49.2795, 3200.0);
        location.Rotation = new ArcGISRotation(55.0, 68.0, 0.0);

        HideIfFound("Main Camera");
        HideIfFound("Ground");
        HideIfFound("Water");
        HideIfFound("VancouverLandmarks");
        HideIfFound("DowntownVancouverGIS");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("Applied VancouverFlood_GIS ArcGIS scene fix.");
    }

    [MenuItem("Tools/Flood Visualizer/Apply GIS Scene Fix")]
    public static void ApplyFromMenu()
    {
        Apply();
    }

    private static void HideIfFound(string objectName)
    {
        var target = GameObject.Find(objectName);

        if (target != null)
        {
            target.SetActive(false);
        }
    }

    private static ArcGISPoint CreatePoint(double longitude, double latitude, double altitude)
    {
        return new ArcGISPoint(longitude, latitude, altitude, ArcGISSpatialReference.WGS84());
    }
}
