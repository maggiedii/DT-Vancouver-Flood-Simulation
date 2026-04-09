# Climate Change Flood Visualizer - Vancouver

A Unity portfolio project that started as a beginner-friendly flood prototype and now includes a GIS-ready downtown Vancouver upgrade path using official City of Vancouver data and ArcGIS Maps SDK for Unity.

## Features
- Stylized 3D Vancouver-inspired scene built with Unity primitive shapes
- Flood water plane that rises and falls with a UI slider
- Live flood level readout in meters
- High-risk warning message when the flood reaches a danger threshold
- Simple landmark cluster including BC Place, Science World, Canada Place, Harbour Centre, and skyline blocks
- GIS-ready upgrade scene with real-world flood scenarios labeled in `CGVD28`
- Scenario button workflow for `High Tide`, `Current 1:500`, and `2100 +1.0 m`
- Official Vancouver open-data download helper for floodplain, building, DEM, orthophoto, and LiDAR metadata

## Controls
- Drag the slider at the bottom of the screen to raise or lower the water level
- Watch the `Flood Level` text update as the water moves
- Look for the `Flood Risk High` warning once the flood reaches `1.5 m` or higher
- In the GIS-ready scene, use the scenario buttons to jump to official planning contexts

## Unity Version
- `6000.3.11f1`

## Folder Structure
- `Assets/Scenes` - playable Unity scenes
- `Assets/Scripts` - gameplay scripts
- `Assets/GIS` - GIS-ready Unity folders for future imported map assets
- `Assets/Materials` - simple scene materials
- `Assets/Prefabs` - reusable prefabs
- `Assets/UI` - UI-related assets
- `GIS_Data` - raw and processed geospatial working files kept outside Unity's `Assets`
- `tools` - helper scripts such as the Vancouver open-data downloader
- `docs` - setup guides and screenshot assets
- `Packages` - Unity package manifest and lock file
- `ProjectSettings` - Unity project settings

## Scenes
- `Assets/Scenes/VancouverFlood_Phase1.unity` - the original plain-Unity prototype
- `Assets/Scenes/VancouverFlood_GIS.unity` - the GIS-ready upgrade scene

## How To Open And Run The Prototype
1. Open this folder in Unity Hub.
2. Use Unity version `6000.3.11f1`.
3. Open the scene at `Assets/Scenes/VancouverFlood_Phase1.unity`.
4. Press Play.
5. Drag the bottom slider to test the flood simulation.

## How To Set Up The GIS Upgrade
- Install ArcGIS Maps SDK for Unity and QGIS first.
- Run `python3 tools/download_vancouver_gis_data.py` from the project root.
- Follow `docs/Vancouver_GIS_Upgrade.md`.
- Open `Assets/Scenes/VancouverFlood_GIS.unity` after building the GIS scene from the Unity menu.

## Default Scene
- `Assets/Scenes/VancouverFlood_Phase1.unity`

## Screenshot Placeholders
- Add a Game view screenshot at `docs/game-view.png`
- Add a Scene view screenshot at `docs/scene-view.png`
- Add a GIS view screenshot at `docs/gis-view.png`

Example markdown after you add them:

```md
![Game View](docs/game-view.png)
![Scene View](docs/scene-view.png)
![GIS View](docs/gis-view.png)
```

## Portfolio Notes
- `VancouverFlood_Phase1` is the simplest version for beginners.
- `VancouverFlood_GIS` is the recruiter-facing upgrade path for GIS and urban-planning portfolios.
- Real-world flood scenario labels in the GIS path are based on City of Vancouver planning references in `CGVD28`.
