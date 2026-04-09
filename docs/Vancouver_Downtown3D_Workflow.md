# Downtown Vancouver 3D Workflow

This workflow turns the City of Vancouver open data into a local Unity scene with:

- local orthophoto ground
- optional local terrain heightmap
- LiDAR-derived 3D building massing
- flooded-building highlighting
- official `2.0`, `3.0`, and `4.0 m CGVD28` flood scenarios

## Unity scene and menu items

The repo now includes:

- `Assets/Scenes/VancouverFlood_Downtown3D.unity`
- `Tools > Flood Visualizer > Build Downtown 3D Scene`
- `Tools > Flood Visualizer > Import Downtown 3D Data`

Build the scene first, then import the processed data.

## Folder layout expected by the importer

Processed files must live here:

```text
GIS_Data/Processed/VancouverDowntown/
  buildings/downtown_buildings_height.geojson
  floodplain/downtown_floodplain.geojson
  metadata/downtown_scene_metadata.json
  orthophoto/downtown_orthophoto.png
  terrain/downtown_heightmap.png
```

The metadata template is here:

- `GIS_Data/Processed/VancouverDowntown/metadata/downtown_scene_metadata.template.json`

Copy it to:

- `GIS_Data/Processed/VancouverDowntown/metadata/downtown_scene_metadata.json`

Then update the values to match your exported downtown clip.

## QGIS export steps

### 1. Create the compact downtown project

1. Open QGIS.
2. Create a new project.
3. Set the project CRS to `EPSG:26910`.
4. Add:
   - City building footprints
   - designated floodplain
   - your downloaded orthophoto tiles
   - your downloaded LiDAR-derived terrain / DSM layers

### 2. Clip the downtown area of interest

Use one compact AOI that covers:

- Canada Place
- Waterfront
- Coal Harbour shoreline
- downtown peninsula edge
- Northeast False Creek
- Science World

Clip all layers to that one AOI polygon.

### 3. Build the height fields

Use the LiDAR workflow to create:

- `DSM` = roof/top surface
- `DTM/DEM` = ground surface
- `nDSM = DSM - DTM`

Then run **Zonal statistics** on the clipped building footprints so the output footprints include:

- `base_m`
- `roof_m`
- `height_m`

The Unity importer expects the output GeoJSON to include those fields.

Recommended field meaning:

- `base_m`: ground/base elevation in `CGVD28` or your chosen local vertical reference
- `roof_m`: roof elevation in the same reference
- `height_m`: `roof_m - base_m`
- `building_id`: a stable building id
- `landmark_name`: optional

### 4. Export the Unity-friendly files

Export these processed files:

1. `downtown_buildings_height.geojson`
   - geometry: polygon or multipolygon
   - CRS: same projected meter-based CRS used in QGIS

2. `downtown_floodplain.geojson`
   - clipped floodplain for the same AOI

3. `downtown_orthophoto.png`
   - a PNG export of the clipped orthophoto

4. `downtown_heightmap.png`
   - a grayscale heightmap PNG for the same AOI
   - use a square resolution that Unity Terrain accepts such as `513 x 513`, `1025 x 1025`, or `2049 x 2049`

5. `downtown_scene_metadata.json`
   - fill in:
     - `origin_easting`
     - `origin_northing`
     - `width_m`
     - `height_m`
     - `scene_zero_level_m`
     - `terrain_min_m`
     - `terrain_max_m`

## Meaning of `scene_zero_level_m`

This keeps the Unity scene and the flood scenarios aligned.

Use:

- `scene_zero_level_m = 2.0`

That means:

- Unity local `Y = 0` visually matches `2.0 m CGVD28`
- the existing scenario buttons still match:
  - `2.0 m`
  - `3.0 m`
  - `4.0 m`

## Import into Unity

1. Put the processed files into the folder structure above.
2. Open Unity.
3. Click `Tools > Flood Visualizer > Build Downtown 3D Scene`.
4. Open `Assets/Scenes/VancouverFlood_Downtown3D.unity`.
5. Click `Tools > Flood Visualizer > Import Downtown 3D Data`.

What the importer does:

- copies the orthophoto into `Assets/GIS/Textures`
- creates a local ground surface
- creates local 3D block buildings from `height_m`
- adds floodable-building components
- imports the floodplain overlay if present

## Test checklist

1. Press Play.
2. Confirm the scene shows:
   - local downtown ground
   - 3D buildings
   - flood scenario UI
   - flooded building count
3. Click `High Tide`, `Current 1:500`, and `2100 +1.0 m`.
4. Check that flooded buildings tint red as water increases.
5. Confirm the `Flooded buildings: X / Y` count changes.

## Common errors

- No buildings appear:
  - `downtown_buildings_height.geojson` is missing
  - the exported GeoJSON does not include `height_m`

- Buildings appear far away:
  - `origin_easting` / `origin_northing` in the metadata do not match the exported coordinates

- Ground is flat:
  - `downtown_heightmap.png` is missing or not a valid Unity Terrain resolution
  - the importer falls back to a textured ground plane on purpose

- Flood highlighting does not react:
  - check that the building fields use the same vertical reference as the water scenarios
  - `base_m` must be comparable to the slider’s displayed `CGVD28` values
