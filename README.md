# Immersive Interactive House — 3D Computer Graphics Exhibition

An interactive first-person 3D virtual exhibition built in **Unity 6 (`6000.6.3f1`)** with the **Universal Render Pipeline (URP)** and **Unity New Input System**. Visitors explore a multi-wing architectural house featuring **18+ hands-on Computer Graphics laboratory stations**, **4 lecture corridors**, **interactive seating & hinged doors**, and **4 standalone playable minigame scenes**—each demonstrating core concepts from a university Computer Graphics curriculum.

---

## Table of Contents
1. [Controls & Navigation](#controls--navigation)
2. [Room-by-Room Computer Graphics Exhibition Guide](#room-by-room-computer-graphics-exhibition-guide)
3. [Standalone Minigame Scenes (4 Scenes)](#standalone-minigame-scenes-4-scenes)
4. [Software Architecture, OOP Hierarchy & Performance](#software-architecture-oop-hierarchy--performance)
5. [Project Folder Structure](#project-folder-structure)
6. [Getting Started](#getting-started)
7. [Asset Attribution & AI Usage Disclosure](#asset-attribution--ai-usage-disclosure)

---

## Controls & Navigation

| Input | Action |
| :--- | :--- |
| **`W` `A` `S` `D`** | First-person walk |
| **`Mouse`** | Look around (cursor locked in gameplay) |
| **`Left Shift`** | Sprint |
| **`Space`** | Jump / Stand up when seated |
| **`E`** | Interact with buttons, doors, seats, wands, portals, or step sliders |
| **`Hold LMB`** | Smoothly drag 3D wall/console sliders; Fire primary wand spell / toggle flashlight |
| **`RMB`** | Cast secondary wand spell / cycle flashlight beam focus / exit fullscreen CCTV |
| **`G`** | Drop currently equipped hand item |
| **`Tab`** | Toggle non-intrusive Room Lecture Notes overlay |
| **`H`** | Toggle Controls Help overlay |
| **`F1` – `F5`** | Quick presentation teleport (`F1` Front Yard, `F2` Study Room, `F3` Playroom, `F4` Backyard Patio, `F5` Garden Area) |
| **`Esc` / `X`** | Instant exit from any standalone minigame back to its parent exhibition room |

---

## Room-by-Room Computer Graphics Exhibition Guide

The house uses a strict front-to-back spatial flow (**Front Yard → Front Foyer → Central Living Room → Wing Corridors → Study Room / Playroom / Backyard & Garden**), with perimeter walls and hinged `InteractiveDoor` transitions so visitors experience every transitional lecture corridor naturally.

### 1. `FrontYard_Start` — Architectural Arrival
- Welcoming cobblestone walkway with curbing, trimmed hedges, lamp posts, interactive bench (`InteractiveSeat`), grounded CCTV security mast, architectural *"3D COMPUTER GRAPHICS EXHIBITION HOUSE"* sign, and full pitched slate-tile house roof.

### 2. `LivingRoom` (`14m × 14m`) — Lighting, Shading, & PBR Materials
- **PBR Material & Shader Showcase (`MaterialShowcaseStation`)**: Live **Metallic (`0–1`)**, **Smoothness (`0–1`)**, and **Procedural Tangent-Space Normal Map (`ON/OFF`)** controls across 4 showcase pedestals (*Matte Clay*, *Normal-Mapped Stone*, *Brushed Steel*, *Polished Gold*).
- **Lighting & Shadow Control Wall (`LightingControlWall`)**: Room/Sunlight dimmer, **Shadow Type Selector** (`None` / `Hard` / `Soft`), **Sun Elevation Angle** slider, and **Shadow Bias (`0.0–0.25`)** slider demonstrating *Shadow Acne* vs. clean shadow mapping.
- **Perlin-Noise Fireplace (`FireplaceController`)**: Toggleable firelight driven by continuous `Mathf.PerlinNoise` intensity modulation and subtle 3D flame jitter.
- **RGB Additive Light Mixing Stage (`RgbLightMixingStage`)**: Three overhead Red, Green, and Blue shadow-casting Spot Lights mixing additively (`R+G=Yellow`, `R+G+B=White`) while projecting overlapping colored shadows.
- **Flat vs. Smooth Shading Comparison (`ShadingComparisonStation`)**: Side-by-side procedural meshes contrasting split per-triangle face normals vs. shared interpolated vertex normals under a rotatable inspection spotlight.
- **Color Temperature & Attenuation Pillar (`ColorTemperatureStation`)**: Cycles realistic Kelvin color temperatures (`1800K` → `3200K` → `5500K` → `9000K`) and Point Light falloff ranges.
- **Surface Mode Trio (`SurfaceModeShowcase`)**: Contrasts **Opaque Lit**, **Transparent Glass**, and **HDR Emissive** self-illumination.
- **Minigame Portal (`AncientRelicVasePortal`)**: Glowing exhibition pedestal launching **`RelicMazeScene`**.

### 3. `StudyRoom` (`14m × 14m`) — Cameras, Projection, & Off-Screen Rendering
All 5 camera stations start in **Power OFF** standby (`0` active off-screen `RenderTexture` cameras) and feature individual physical **`[E] POWER: ON / OFF`** switches plus automatic full power-off on room exit:
- **Multi-Camera CCTV Wall & PiP Console (`CCTVSecurityStation`)**: 4 live `RenderTexture` feeds throttled to `30 Hz`, Pan-Tilt-Zoom (PTZ) controls, **Picture-in-Picture (`Camera.rect`)** viewport toggle, and launch pod for **`CCTVAnomalyScene`**.
- **Projection, FOV & Clipping Plane Diorama (`ProjectionAndFrustumLab`)**: Switches **Perspective vs. Orthographic** projection, adjusts **FOV / Ortho Size**, and slides **Near/Far Clipping Planes** (slicing through a hollow crate to reveal hidden geometry inside) while rendering a live 3D translucent **Viewing Frustum** mesh.
- **Layer-Vision Culling Scanner (`CameraCullingStation`)**: Cycles `Camera.cullingMask` bitmasks (`Normal`, `Optical X-Ray` isolating `HiddenOpticalLayer`, and `Overlay`).
- **RenderTarget Resolution & Texture Filtering (`RenderQualityStation`)**: Side-by-side `64×64 (Point / Nearest)` vs. `512×512 (Bilinear)` feeds with `2.0x` magnification to expose texel aliasing.
- **Framebuffer Clear Flags Demo (`CameraClearFlagsStation`)**: Cycles `Skybox`, `SolidColor`, and `DepthOnly` (preserving previous color-buffer pixels for hall-of-mirrors motion trails).

### 4. `Playroom` (`14m × 14m`) — 3D Transformations, Hierarchy, Meshes, & Interpolation
- **Articulated Robot Arm & Scene Graph Hierarchy (`RobotArmHierarchyStation`)**: 4-joint arm (`Base Yaw → Shoulder Pitch → Elbow Pitch → Gripper Claw`) demonstrating `M_world = M_parent · M_local` with toggleable **Local vs. World RGB Coordinate Axes**.
- **TRS Matrix Sandbox & Solar Orrery (`TrsMatrixAndOrreryStation`)**: Nested `Sun → Earth → Moon` orrery alongside a live **TRS Cube** displaying its real-time **4×4 Homogeneous Matrix (`M = T · R · S`)** with Uniform/Non-Uniform scale modes.
- **Procedural Mesh & Wireframe Generator (`ProceduralMeshStation`)**: Pure C# `Mesh` construction (`Cube`, `Pyramid`, `Octahedron`, `10×10 Wave Grid`) with trigonometric vertex deformation, `RecalculateNormals()`, and triangle wireframe overlay.
- **2D-to-3D Extrusion & Rotational Lathe Lab (`ExtrusionAndLatheStation`)**: Displays a 2D cross-section swept via **Linear Extrude** or **360° Rotational Lathe** (`x = r·cos(θ), z = r·sin(θ)`), adjustable radial segments (`4–32`), and vertex normal / wireframe overlays.
- **Keyframe & Spline Interpolation Race (`InterpolationRaceStation`)**: 3 shuttles racing across 4 waypoints comparing **Linear (`Vector3.Lerp`)**, **Smoothstep (`Mathf.SmoothStep`)**, and **Catmull-Rom Spline + `Quaternion.Slerp`** banking.
- **Hologram Arcade Portal (`TransformPuzzlePortal`)**: Launches **`TransformPuzzleScene`**.

### 5. `Backyard_Outdoor` & `Garden_Area` — Particle Systems, Fog, & VFX Optimization
- **4 Sculpted Weather Pedestals & Wall Control Panel (`WeatherPresetPedestal`, `WeatherWallControlPanel`)**: Toggle *Clear Sky*, *Heavy Rain (World Collision + Roof Blocking)*, *Turbulent Snowfall (Perlin Noise + Alpha Blending)*, and *Dense Mystical Fog (`ExponentialSquared`)* with live 3D wall sliders for Emission Density, Size, Gravity/Speed, and Fog Density.
- **Overdraw vs. Optimized Particle Demo & Central Mana Fountain (`PatioFountainAndOptimization`)**: Live particle counter contrasting high-overdraw `AlwaysSimulate` vs. capped `ParticleSystemCullingMode.Pause`, plus gravity + collision splash sub-emitters.
- **4 Advanced Shuriken Particle Technique Stations (`GardenParticleDemoStation`)**: **3D Mesh Particles**, **Ribbon `Trails` Swarm**, **Procedural `4×4` Flipbook `TextureSheetAnimation`**, and **Dynamic `Lights` + `Triggers` Color-Shift Zone**.
- **4 Dual-Action Magic Wands (`MagicWandItem`)**: *Inferno*, *Glacier*, *Arcane*, and *Tempest* wands supporting both Left-Click projectiles and Right-Click area bursts, with automatic rack recall and prop reset on exiting `Garden_Area`.
- **Center Teleport Pedestal & Rear Wall Sign (`WandRangePortal`)**: Wand-gated button replacing the center brazier; requires holding any Garden wand to enter **`WandRangeScene`**.

---

## Standalone Minigame Scenes (4 Scenes)

All 5 scenes are registered in `EditorBuildSettings.scenes` and linked through the persistent `SceneTransitionManager` async loading screen:

1. **`Assets/Scenes/RelicMazeScene.unity` — *The Dark Relic Maze***
   - Pitch-black enclosed labyrinth with **3 pre-built solvable layouts (`A/B/C`)**, randomized spawn, exit portal, and **3–5 PBR relics** per run.
   - Equipped **Tactical Flashlight** (`LMB` On/Off, `RMB`/`R` Wide Flood vs. Focused Specular Beam) illuminates metallic/normal-mapped relics so they glint and can be collected.
2. **`Assets/Scenes/CCTVAnomalyScene.unity` — *CCTV Anomaly Observation Duty***
   - **7 brightly lit surveillance rooms** viewed from a control room with a **Baseline Observation Phase** (`Space`/`Enter` to start shift), locked **Fullscreen CCTV Mode** (`F`, `A/D` or `Arrows` to cycle, `LMB`/`E` to report, `Esc`/`RMB` to exit fullscreen), **8 anomaly types** (Extra Object, Disappearance, Moved/Rotated, Scale Distortion, Neon Color Shift, Lighting Anomaly, Anti-Gravity Levitation, Ghost Silhouette), and a Victory End Screen (`5/5 Anomalies Fixed`).
3. **`Assets/Scenes/TransformPuzzleScene.unity` — *3D Spatial TRS Alignment Challenge***
   - Futuristic calibration chamber with a **24-variant composite 3D sculpture library** testing Translation, Multi-Axis Rotation, and Uniform/Non-Uniform Scaling via a 12-button 3D Console (`[E]`) or keyboard shortcuts (`1/2/3` + `Arrows/Q/Z`, `[N]` next variant), live 4×4 matrix telemetry, and a 4-stage Victory End Screen.
4. **`Assets/Scenes/WandRangeScene.unity` — *Arcane Wand Target Range***
   - Moonlit stone-walled shooting gallery auto-equipping the exact Magic Wand brought from `Garden_Area` (with `[1–4]` element switching).
   - Spawns randomized waves of **6–9 rune targets** across 10 anchors with **6 randomized behaviors** (*Stationary*, *Horizontal Strafe*, *Vertical Hover*, *Pulsing Scale*, *Figure-8 Orbit*, *Phase-Blink*) and a 3-layer Shuriken particle shatter explosion on hit.

---

## Software Architecture, OOP Hierarchy & Performance

### Core OOP Hierarchy
- **`IInteractable`** (`Assets/Scripts/Core/IInteractable.cs`): Unified interaction contract (`Interact()`, `GetPromptText()`) implemented across buttons, sliders, doors, seats, wands, and portals.
- **`IHandItem`** (`Assets/Scripts/Core/HandItemSystem.cs`): Polymorphic hand-held item interface (`OnEquip()`, `OnUnequip()`, `OnUsePrimary()`, `OnUseSecondary()`) implemented by `MagicWandItem` and `FlashlightItem`.
- **`ExhibitionStationBase`** (`Assets/Scripts/Core/ExhibitionStationBase.cs`): Abstract `MonoBehaviour` encapsulating owner-room zone registration, automatic room-exit resets, power/activity gating, and shared 3D raycast-plane slider dragging—inherited cleanly by all 10 StudyRoom and Playroom lab stations.
- **`MinigamePortalBase`** (`Assets/Scripts/Core/MinigamePortalBase.cs`): Abstract `IInteractable` Template Method base class unifying precondition gating (`CanEnterMinigame`), consistent rich-text progress formatting (`FormatProgressStatus`), and async loading across `AncientRelicVasePortal`, `TransformPuzzlePortal`, and `WandRangePortal`.

### Zero-Downgrade Performance Optimizations (`HousePerformanceOptimizer`)
- **3-Tier Zone Load Policy**:
  1. **Active Room (`100%`)**: Full particle emission and station updates in the player's current zone.
  2. **CCTV Standby (`~22%`)**: Keeps LivingRoom and Garden ambience gently alive while inside `StudyRoom` so live CCTV feeds show active rooms at minimal GPU/CPU cost.
  3. **Idle / Outside (`0%`)**: Pauses Playroom animations, turns off distant background particles, and powers OFF all 5 `StudyRoom` stations outside `StudyRoom`.
- **Default Power OFF in `StudyRoom`**: Entering `StudyRoom` keeps `0` off-screen `RenderTexture` cameras active until the visitor manually toggles a station's `[E] Power ON/OFF` switch; quad CCTV feeds throttle to `30 Hz` manual `Camera.Render()`.
- **Batching & Shadows**: `100%` of materials enable **GPU Instancing**, static walls/floors/ceilings/roof meshes use **`StaticEditorFlags.BatchingStatic`**, and minor decorative sconces/lamps set `LightShadows.None` while preserving crisp soft shadows on key hero lights.

---

## Project Folder Structure

```text
FP_Grafkom_House_Exhib/
├── .gitignore
├── README.md
├── Assets/
│   ├── Materials/
│   │   ├── Architecture/     # Pitched roof tiles, cobblestone, decor & CCTV bracket PBR materials
│   │   ├── House/            # Core walls, floors, trims & corridor materials
│   │   ├── LivingRoom/       # PBR showcase, normal maps & Relic Maze materials
│   │   ├── Patio/            # Weather, fountain, wand & garden particle materials
│   │   ├── Playroom/         # Robot arm, orrery, procedural mesh & TRS puzzle materials
│   │   └── StudyRoom/        # RenderTexture screen, power-off standby & frustum materials
│   ├── Prefabs/
│   │   ├── LivingRoom/       # LivingRoom & Relic Maze reusable prefabs
│   │   ├── Patio/            # 4 Dual-Action Magic Wand prefabs & projectile VFX prefabs
│   │   ├── Playroom/         # Robot Arm & Hologram Arcade Portal prefabs
│   │   └── StudyRoom/        # StudyRoom camera & monitor prefabs
│   ├── Scenes/
│   │   ├── SampleScene.unity
│   │   ├── RelicMazeScene.unity
│   │   ├── CCTVAnomalyScene.unity
│   │   ├── TransformPuzzleScene.unity
│   │   └── WandRangeScene.unity
│   └── Scripts/
│       ├── Core/             # PlayerController, PlayerInteraction, HandItemSystem,
│       │                     # ExhibitionStationBase, MinigamePortalBase, InteractiveDoor,
│       │                     # InteractiveSeat, SceneTransitionManager, HousePerformanceOptimizer
│       ├── Rooms/
│       │   ├── LivingRoom/   # PBR, Lighting, Fireplace, RGB Stage, Shading, Kelvin, Vase Portal
│       │   ├── Patio/        # Weather, Fountain, Wands, Projectiles, Garden Demos, Wand Range
│       │   ├── Playroom/     # Robot Arm, TRS/Orrery, Procedural Mesh, Lathe, Spline Race, TRS Game
│       │   ├── RelicMaze/    # Flashlight, Relic Collectibles, Exit Portal, 3-Layout Maze Manager
│       │   └── StudyRoom/    # CCTV Wall, Frustum Lab, Culling, Resolution, ClearFlags, CCTV Game
│       └── UI/               # ExhibitionUIManager, RoomTriggerZone
├── Packages/
└── ProjectSettings/
```

---

## Getting Started

1. Open the repository folder in **Unity Hub** using **Unity `6000.6.3f1`** (or compatible Unity 6 URP release).
2. Open `Assets/Scenes/SampleScene.unity`.
3. Verify all 5 scenes are enabled in **File → Build Profiles / Build Settings** (`SampleScene`, `RelicMazeScene`, `CCTVAnomalyScene`, `TransformPuzzleScene`, `WandRangeScene`).
4. Press **Play** to spawn in `FrontYard_Start` and explore the exhibition (or press `F1`–`F5` to jump directly between rooms during a live presentation).

---

## Asset Attribution & AI Usage Disclosure

- **3D Models, Textures & Materials**: All 3D architectural geometry, furniture, exhibition consoles, procedural meshes, albedo textures, and tangent-space normal maps in this project were **100% custom-authored and procedurally generated in Unity URP** using Unity primitives, C# procedural `Mesh` builders, and C# `Texture2D` procedural generators. **No paid or external third-party 3D/texture asset packs** were used (only Unity's built-in URP, Input System, ProBuilder, and TextMeshPro packages).
- **AI Assistance Disclosure**: Generative AI (Google Antigravity coding assistant) was used transparently during development to assist with iterative C# script engineering, procedural texture/mesh generation scripts, scene assembly automation, refactoring, and automated Play Mode regression verification. All architecture decisions, curriculum alignment, visual verification, and final testing were directed and reviewed by the project author.
