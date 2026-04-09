# Downtown Vancouver GIS Upgrade Guide

This guide upgrades the beginner flood simulator into a GIS-ready downtown Vancouver project using official Vancouver data and the ArcGIS Maps SDK for Unity.

## What is already implemented in this repo

- A new GIS-ready scene target: `Assets/Scenes/VancouverFlood_GIS.unity`
- A scenario button script: `Assets/Scripts/FloodScenarioController.cs`
- An upgraded water controller that can show `CGVD28` levels
- GIS placeholder folders in `Assets/GIS`
- A helper downloader for official Vancouver datasets: `tools/download_vancouver_gis_data.py`

## 1. Install the GIS tools

### ArcGIS Maps SDK for Unity

1. Open your project in Unity.
2. Download the ArcGIS Maps SDK for Unity from one of Esri's official sources:
   - Unity Asset Store
   - Esri downloads page
3. In Unity, open `Window > Package Manager`.
4. If you downloaded a `.tgz` file, click the `+` button and choose `Add package from tarball`.
5. Select the ArcGIS tarball file.

Official install guide:
- https://developers.arcgis.com/unity/install-and-set-up/

### QGIS for Mac

1. Download QGIS for macOS.
2. Install it normally.

Official QGIS download page:
- https://qgis.org/download/

## 2. Download the official Vancouver datasets

From the repo root, run:

```bash
python3 tools/download_vancouver_gis_data.py
```

This saves files here:

- `GIS_Data/Raw/Vancouver/designated-floodplain.geojson`
- `GIS_Data/Raw/Vancouver/building-footprints-2015.geojson`
- `GIS_Data/Raw/Vancouver/digital-elevation-model-metadata.json`
- `GIS_Data/Raw/Vancouver/orthophoto-imagery-2022-metadata.json`
- `GIS_Data/Raw/Vancouver/lidar-2022-metadata.json`
- `GIS_Data/Processed/VancouverDowntown/downtown_tile_links.json`
- `GIS_Data/Processed/VancouverDowntown/downtown_tile_links.md`
- `GIS_Data/Processed/VancouverDowntown/digital_elevation_model_guide.md`

The metadata files give you the official tile download URLs for orthophoto and LiDAR. The downtown guide filters those links to a small downtown Vancouver area of interest.

## 3. Build the GIS-ready Unity scene

1. Open the Unity project.
2. Wait for Unity to compile scripts.
3. Click `Tools > Flood Visualizer > Build GIS Scene`.
4. Unity will create `Assets/Scenes/VancouverFlood_GIS.unity`.

What the builder adds:

- a duplicate of the working prototype scene
- a GIS placeholder root for ArcGIS and official datasets
- a polished GIS UI with title, scenario panel, and source note
- three scenario buttons:
  - `High Tide`
  - `Current 1:500`
  - `2100 +1.0 m`

## 4. Add ArcGIS after the package is installed

1. Open `Assets/Scenes/VancouverFlood_GIS.unity`.
2. Click `Tools > ArcGIS Maps SDK > Map Creator`.
3. Paste your ArcGIS API key in the authentication section.
4. Create a `Local Scene`.
5. Use:
   - Basemap: `Imagery` or `Imagery Hybrid`
   - Elevation: `Terrain 3D`
6. Center the scene near:
   - Latitude: `49.286`
   - Longitude: `-123.116`

ArcGIS authentication:
- https://developers.arcgis.com/unity/authentication/

## 5. Prepare the downtown Vancouver clip in QGIS

1. Open QGIS.
2. Create a new project.
3. Set the project CRS to `EPSG:26910`.
4. Load:
   - `designated-floodplain.geojson`
   - `building-footprints-2015.geojson`
   - orthophoto and LiDAR metadata for tile selection
   - the DEM guide if you want the official 2013 raster download link
5. Use `downtown_tile_links.md` to identify the orthophoto and LiDAR tiles you want to download next.
6. Draw a polygon around your downtown area of interest.
7. Clip the floodplain and footprints to that polygon.
8. Save the outputs to `GIS_Data/Processed/VancouverDowntown`.

Recommended first downtown extent:

- Canada Place
- Waterfront
- Coal Harbour
- False Creek
- Science World

## 6. Use the real Vancouver flood scenarios

The new GIS scene is set up around these planning levels:

- `2.0 m CGVD28` for high tide / king tide context
- `3.0 m CGVD28` for current `1:500` coastal flood
- `4.0 m CGVD28` for `2100 1:500 + 1.0 m sea-level rise`

Important note:

- `4.6 m CGVD28` is a design crest / protection target, not the water-surface scenario shown by the slider.

## 7. Common errors

- Blank ArcGIS map:
  - the plugin is not imported yet
  - the API key is missing or invalid
- Scene still looks like the old version:
  - rebuild the GIS scene from `Tools > Flood Visualizer > Build GIS Scene`
  - reopen `Assets/Scenes/VancouverFlood_GIS.unity`
- Water does not move:
  - make sure the `Canvas` has both `WaterLevelController` and `FloodScenarioController` references assigned
- Flood numbers look wrong:
  - make sure the new scene uses `CGVD28` labels
  - do not mix `Chart Datum` values from tide stations with City planning values

## Sources

- Vancouver shoreline flood planning report:
  - https://vancouver.ca/files/cov/vancouver-shoreline-flood-protection-design-reference-final-report.pdf
- City sea-level-rise adaptation page:
  - https://vancouver.ca/home-property-development/mitigating-sea-level-rise.aspx
- Designated floodplain:
  - https://opendata.vancouver.ca/explore/dataset/designated-floodplain/map/
- Orthophoto imagery 2022:
  - https://opendata.vancouver.ca/explore/dataset/orthophoto-imagery-2022/table/
- LiDAR 2022:
  - https://opendata.vancouver.ca/explore/dataset/lidar-2022/map/?location=12
- Building footprints 2015:
  - https://opendata.vancouver.ca/explore/dataset/building-footprints-2015/table/
- Digital elevation model:
  - https://opendata.vancouver.ca/explore/dataset/digital-elevation-model/
