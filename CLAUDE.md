# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

This is a Unity mixed reality project integrating SMPL-X human body models with AMASS motion capture data for VR/MR applications. The project combines:
- **SMPL-X body models** (parametric human body representation)
- **AMASS motion data** (human motion capture dataset)
- **Mixed Reality Toolkit (MRTK)** for VR/MR interaction
- **Unity XR** with Meta OpenXR support

**Unity Version**: 2022.3.62f2

**Target Platform**: Mixed Reality (Meta Quest/OpenXR)

## Core Architecture

### SMPLX System (Assets/SMPLX/)
The SMPLX component (`Assets/SMPLX/Scripts/SMPLX.cs`) is the core body model controller:
- Manages parametric body shape via beta parameters (10 shape components)
- Handles facial expressions (10 expression components)
- Applies pose correctives (486 blend shapes) with quality levels for performance tuning
- Performs joint position recalculation when body shape changes
- Provides coordinate system conversion between SMPL-X (OpenGL) and Unity

**Key Methods**:
- `SetBetaShapes()` - Apply body shape parameters
- `SnapToGroundPlane()` - Position model feet at y=0
- `UpdateJointPositions()` - Recalculate joint positions after shape changes
- `SetHandPose()` / `SetBodyPose()` - Apply predefined poses

### Animation System (Assets/Scripts/SMPLXAnimator.cs)
The `AMASSMotionPlayer` component drives SMPL-X models with AMASS motion data:
- Loads JSON-converted motion capture data
- Applies frame-by-frame animation to SMPLX joints
- Handles axis-angle to quaternion conversion with coordinate system transformation
- Manages root translation and rotation

**Critical Implementation Details**:
- **Coordinate System Alignment**: AMASS data (OpenGL, right-handed) → Unity (left-handed)
  - Global orientation: Uses `GlobalOrientationToQuaternion()` with Euler(-90, 180, 0) correction
  - Translation: X-axis inverted, transformed by coordinate correction quaternion
  - Joint rotations: Y and Z axes inverted in `AxisAngleToQuaternion()`
- **Joint Name Mapping**: Left/right sides are swapped in `BODY_JOINT_NAMES` array to match Unity's coordinate system
- **Data Flow**:
  1. Parse JSON motion data (MiniJSON parser included)
  2. Build joint hierarchy map via `BuildJointMap()`
  3. Apply frames in `ApplyFrame()`: global_orient → trans → body_pose → hand_poses

### Data Pipeline

**AMASS → Unity Pipeline**:
1. **Python Converter** (`AMASS_converter.py`):
   - Converts AMASS `.npz` files to JSON
   - Extracts: `global_orient` (3), `body_pose` (63), `trans` (3), hand poses (90 each)
   - Output: `Assets/Animations/` preserving directory structure

2. **Unity Import**:
   - JSON files assigned to `AMASSMotionPlayer.motionJsonFile`
   - Parsed at runtime using embedded MiniJSON parser

**Usage**:
```bash
# Convert single AMASS file
python AMASS_converter.py path/to/amass_file.npz

# Batch convert directory
python AMASS_converter.py path/to/amass_directory/
```

## Common Development Commands

### Build & Run
This is a Unity project - building is done through Unity Editor:
1. Open project in Unity 2022.3.62f2
2. **File → Build Settings** → Select target platform
3. For Meta Quest: Switch to Android platform, enable OpenXR
4. **Build and Run** or **Build**

### Testing in Editor
- **Play Mode**: Click Play button in Unity Editor
- **XR Device Simulator**: Available via MRTK for testing VR without headset
- **Scene**: Main test scene is `Assets/Scenes/TestScene1010.unity`

### Python Tools
```bash
# Convert AMASS motion data
python AMASS_converter.py <input.npz or directory> [-q for quiet mode]
```

## Key Files & Components

### Core Scripts
- `Assets/SMPLX/Scripts/SMPLX.cs` - SMPLX body model controller with pose correctives
- `Assets/Scripts/SMPLXAnimator.cs` - AMASS motion playback (named `AMASSMotionPlayer` class)
- `Assets/SMPLX/Scripts/SMPLXBenchmark.cs` - Performance testing

### Prefabs
- `Assets/SMPLX/Prefabs/smplx-*` - Full models with shape, expression, and pose correctives
- `Assets/SMPLX/Prefabs/smplx-*-se` - Shape and expression only (no pose correctives)
- `Assets/SMPLX/Prefabs/smplx-*-basic` - Lightweight models for performance

### Resources
- `Assets/SMPLX/Resources/smplx_betas_to_joints_*.json` - Joint regression matrices for body shape adaptation

## Important Implementation Notes

### Coordinate System Conversions
The project involves **two different coordinate systems** that must be carefully managed:

**SMPL-X (OpenGL)**: X-Right, Y-Up, Z-Back (right-handed)
**Unity**: X-Left, Y-Up, Z-Back (left-handed)

**When modifying animation code**:
- Global orientation requires `Quaternion.Euler(-90f, 180f, 0f)` correction
- Translation X-axis must be negated and transformed
- Local joint rotations: negate Y and Z axes in axis-angle conversion
- DO NOT modify these conversions without understanding the full coordinate transformation chain

### SMPLX Joint Hierarchy
- 55 total joints (22 body + 30 hand joints + 3 facial)
- Body joints: pelvis (root) + 21 articulated joints
- Joint 0 (pelvis) rotation = `global_orient`, other joints = `body_pose`
- Hand joints: 15 per hand, optional animation controlled by `animateHands` flag

### Pose Correctives Performance
Three quality levels available via `poseCorrectivesQuality`:
- **0 (High)**: All 54 joints - best quality, highest cost
- **1 (Medium)**: 24 joints (no hands) - balanced
- **2 (Low)**: 6 joints (knees, elbows, wrists) - mobile-friendly

### Git Current State
- **Current branch**: `environment`
- **Main branch**: `main`
- **Recent work**: Environment setup, SMPLX animator coordinate system fixes

## Mixed Reality Toolkit Integration

**MRTK Packages** (v4.0.0-pre.1):
- Core, Input, Spatial Manipulation, UX Components
- Custom packages in `Packages/MixedReality/`

**XR Setup**:
- Meta OpenXR (v1.0.4)
- Unity OpenXR (v1.14.3)
- URP (Universal Render Pipeline) v14.0.12

## Known Issues & Gotchas

1. **Mesh Cloning on Shape Change**: First beta shape modification clones the shared mesh, significantly increasing scene file size. Avoid multiple instanced bodies with different shapes.

2. **Left/Right Joint Naming**: Joint names in code are intentionally swapped (left↔right) to account for coordinate system differences. Do not "fix" this - it's correct.

3. **AMASS Data Requirements**: Only AMASS Stage II files (with `poses` and `trans` keys) are supported. Stage I marker data cannot be converted.

4. **Performance**: Pose correctives are expensive. Use quality levels appropriately for target platform (mobile vs desktop).

5. **Scene File**: Scene saves can be slow with multiple modified SMPLX instances due to mesh duplication.

## License & Attribution

SMPL-X models are licensed under the SMPL-X Model License:
- https://smpl-x.is.tue.mpg.de/modellicense
- Publications must cite SMPL-X paper per license terms
