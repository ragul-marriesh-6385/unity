# Bergstadt Map V1

Generated scene:

- `Assets/Scenes/Bergstadt/Bergstadt_Map_V1.unity`

Regenerate from Unity:

- Open Unity.
- Use `Tools > Bergstadt > Build Map V1`.

Regenerate from command line:

```powershell
& 'C:\Program Files\Unity\Hub\Editor\6000.0.71f1\Editor\Unity.exe' -batchmode -quit -projectPath 'E:\UNITY\Car-Simulator-unity-Project' -executeMethod BergstadtCityBuilder.BuildMapV1 -logFile 'E:\UNITY\Car-Simulator-unity-Project\BergstadtBuild.log'
```

## Current Content

- 4 km x 4 km German-style driving simulator map.
- A8-style autobahn section with ramps.
- B27 ring road and main city arterial.
- Altstadt old-town core with Rathausplatz, Bahnhof, hospital, police HQ, tram/bus priority corridor, and pedestrian crossings.
- Weststadt Zone 30 residential district with a school crossing and right-before-left training.
- Neustadt commercial district with roundabout and delivery traffic.
- Industriepark with truck yard, logistics depot, and reversing pad.
- Bergwald mountain/terrain road with hairpins, tunnel section, forest, and hill terrain.
- Training campus with P+R start, cone course, parking markings, and emergency braking strip.
- Placeholder AI traffic routes for commuter traffic, delivery vans, industrial trucks, and bus/tram-priority traffic.
- Scenario trigger zones for school crossing, autobahn merge, central pedestrian/tram conflict, roundabout, truck yard, mountain hairpin/tunnel, and closed-campus practice.

## Important Scripts

- `Assets/Editor/BergstadtCityBuilder.cs`
- `Assets/Scripts/Bergstadt/BergstadtRoadSegment.cs`
- `Assets/Scripts/Bergstadt/BergstadtIntersectionController.cs`
- `Assets/Scripts/Bergstadt/BergstadtScenarioZone.cs`
- `Assets/Scripts/Bergstadt/BergstadtAiRoute.cs`
- `Assets/Scripts/Bergstadt/BergstadtSimpleTrafficVehicle.cs`

## Asset Notes

The first pass uses existing project assets where available, especially Vehicle Physics Pro vehicles and road materials. No paid or external Unity Asset Store packages were downloaded for this version. If final art assets are needed later, use free or properly licensed packages and keep them in a separate art folder before replacing the procedural placeholders.
