# Climate Change Flood Visualizer - Vancouver

A beginner-friendly Unity portfolio project that shows a stylized Vancouver waterfront and lets the viewer raise or lower flood water in real time.

## Features
- Stylized 3D Vancouver-inspired scene built with Unity primitive shapes
- Flood water plane that rises and falls with a UI slider
- Live flood level readout in meters
- High-risk warning message when the flood reaches a danger threshold
- Simple landmark cluster including BC Place, Science World, Canada Place, Harbour Centre, and skyline blocks

## Controls
- Drag the slider at the bottom of the screen to raise or lower the water level
- Watch the `Flood Level` text update as the water moves
- Look for the `Flood Risk High` warning once the flood reaches `1.5 m` or higher

## Unity Version
- `6000.3.11f1`

## Folder Structure
- `Assets/Scenes` - playable Unity scenes
- `Assets/Scripts` - gameplay scripts
- `Assets/Materials` - simple scene materials
- `Assets/Prefabs` - reusable prefabs
- `Assets/UI` - UI-related assets
- `Packages` - Unity package manifest and lock file
- `ProjectSettings` - Unity project settings

## How To Open And Run
1. Open this folder in Unity Hub.
2. Use Unity version `6000.3.11f1`.
3. Open the scene at `Assets/Scenes/VancouverFlood_Phase1.unity`.
4. Press Play.
5. Drag the bottom slider to test the flood simulation.

## Default Scene
- `Assets/Scenes/VancouverFlood_Phase1.unity`

## Screenshot Placeholders
- Add a Game view screenshot at `docs/game-view.png`
- Add a Scene view screenshot at `docs/scene-view.png`

Example markdown after you add them:

```md
![Game View](docs/game-view.png)
![Scene View](docs/scene-view.png)
```

## Portfolio Notes
This version intentionally uses plain Unity only. It avoids GIS plugins and real-world data so the project stays beginner-friendly, easy to explain, and realistic to complete as a first portfolio piece.
