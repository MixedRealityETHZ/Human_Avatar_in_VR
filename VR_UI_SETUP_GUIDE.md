# VR Animation Control UI Setup Guide for Quest 3

This guide explains how to set up a VR-compatible UI canvas in Unity to control SMPLX animation playback on Quest 3.

## Prerequisites
- Unity project with SMPLX and AMASSMotionPlayer setup
- XR Interaction Toolkit installed
- TextMeshPro package installed
- Quest 3 device configured in project settings

## Step 1: Create the Canvas

1. **Create World Space Canvas**
   - Right-click in Hierarchy → UI → Canvas
   - Rename to "AnimationControlPanel"
   - In Canvas component:
     - Set **Render Mode** to `World Space`
     - Set **Width** to `600`
     - Set **Height** to `800`
   - In Transform:
     - Position: `(0, 1.5, 2)` (1.5m high, 2m in front of camera)
     - Rotation: `(0, 0, 0)`
     - Scale: `(0.001, 0.001, 0.001)` (makes UI readable at distance)

2. **Add Canvas Scaler**
   - Canvas Scaler should be added automatically
   - Set **Dynamic Pixels Per Unit** to `10`

3. **Add Graphic Raycaster**
   - Should be added automatically
   - This allows XR ray interactors to hit the UI

4. **Make Canvas Interactable in VR**
   - Add Component: **Tracked Device Graphic Raycaster** (if using XR Interaction Toolkit)
   - OR keep the default **Graphic Raycaster** (works with XR Ray Interactor)

## Step 2: Create UI Layout

### 2.1 Background Panel
1. Right-click Canvas → UI → Panel
2. Rename to "BackgroundPanel"
3. Set color to semi-transparent dark (e.g., RGBA: 0, 0, 0, 200)
4. Stretch to fill canvas (Anchor: stretch-stretch)

### 2.2 Title Text
1. Right-click BackgroundPanel → UI → Text - TextMeshPro
2. Rename to "TitleText"
3. Set text to "Animation Control"
4. Font Size: 48
5. Alignment: Center, Top
6. Position at top of panel

### 2.3 Mode Selection (Toggle Group)
1. **Create Mode Panel**
   - Right-click BackgroundPanel → UI → Panel
   - Rename to "ModePanel"
   - Position near top, below title
   - Set size: Width 500, Height 80

2. **Create Toggle Group**
   - Add Component to ModePanel: **Toggle Group**
   - Check "Allow Switch Off" = FALSE

3. **Create Speed Mode Toggle**
   - Right-click ModePanel → UI → Toggle
   - Rename to "SpeedModeToggle"
   - Position: Left side of panel
   - In Toggle component:
     - Set **Group** to ModePanel's Toggle Group
     - Check **Is On** = TRUE
   - Edit label text: "Speed Multiplier"

4. **Create Duration Mode Toggle**
   - Duplicate SpeedModeToggle
   - Rename to "DurationModeToggle"
   - Position: Right side of panel
   - In Toggle component:
     - Set **Group** to ModePanel's Toggle Group
     - Check **Is On** = FALSE
   - Edit label text: "Total Duration"

### 2.4 Speed Controls Panel
1. **Create Speed Panel**
   - Right-click BackgroundPanel → UI → Panel
   - Rename to "SpeedControlsPanel"
   - Position below ModePanel
   - Set size: Width 500, Height 120

2. **Add Speed Label**
   - Right-click SpeedControlsPanel → UI → Text - TextMeshPro
   - Rename to "SpeedLabel"
   - Text: "Speed Multiplier:"
   - Position at top-left

3. **Add Speed Value Text**
   - Right-click SpeedControlsPanel → UI → Text - TextMeshPro
   - Rename to "SpeedValueText"
   - Text: "1.0x"
   - Position at top-right
   - Alignment: Right

4. **Add Speed Slider**
   - Right-click SpeedControlsPanel → UI → Slider
   - Rename to "SpeedSlider"
   - Position below labels
   - Set Width: 480
   - In Slider component:
     - Min Value: 0.1
     - Max Value: 3.0
     - Value: 1.0
     - Whole Numbers: FALSE

### 2.5 Duration Controls Panel
1. **Create Duration Panel**
   - Right-click BackgroundPanel → UI → Panel
   - Rename to "DurationControlsPanel"
   - Position in SAME location as SpeedControlsPanel (will be toggled)
   - Set size: Width 500, Height 120

2. **Add Duration Label**
   - Right-click DurationControlsPanel → UI → Text - TextMeshPro
   - Rename to "DurationLabel"
   - Text: "Total Duration (seconds):"
   - Position at top-left

3. **Add Duration Value Text**
   - Right-click DurationControlsPanel → UI → Text - TextMeshPro
   - Rename to "DurationValueText"
   - Text: "5.0s"
   - Position at top-right
   - Alignment: Right

4. **Add Duration Slider**
   - Right-click DurationControlsPanel → UI → Slider
   - Rename to "DurationSlider"
   - Position below labels
   - Set Width: 480
   - In Slider component:
     - Min Value: 1.0
     - Max Value: 30.0
     - Value: 5.0
     - Whole Numbers: FALSE

### 2.6 Playback Buttons
1. **Create Buttons Panel**
   - Right-click BackgroundPanel → UI → Panel
   - Rename to "ButtonsPanel"
   - Position below control panels
   - Height: 80

2. **Add Play/Pause Button**
   - Right-click ButtonsPanel → UI → Button - TextMeshPro
   - Rename to "PlayPauseButton"
   - Size: 150 x 60
   - Position: Left side
   - Button text: "Play"
   - Font Size: 32

3. **Add Stop Button**
   - Duplicate PlayPauseButton
   - Rename to "StopButton"
   - Position: Center
   - Button text: "Stop"

4. **Add Reset Button**
   - Duplicate PlayPauseButton
   - Rename to "ResetButton"
   - Position: Right side
   - Button text: "Reset"

### 2.7 Info Display
1. **Create Info Panel**
   - Right-click BackgroundPanel → UI → Panel
   - Rename to "InfoPanel"
   - Position at bottom
   - Height: 150

2. **Add Info Text**
   - Right-click InfoPanel → UI → Text - TextMeshPro
   - Rename to "InfoText"
   - Text: "Original: 0.00s\nCurrent: 0.00s\nSpeed: 1.00x\nInterpolation: ON"
   - Font Size: 24
   - Alignment: Left, Top
   - Enable **Auto Size** for better fit

3. **Add Current Mode Text**
   - Right-click InfoPanel → UI → Text - TextMeshPro
   - Rename to "CurrentModeText"
   - Text: "Mode: Speed Multiplier"
   - Font Size: 20
   - Position at bottom of InfoPanel

## Step 3: Connect Components

1. **Add AnimationUIController Script to Canvas**
   - Select AnimationControlPanel (Canvas)
   - Add Component → AnimationUIController script
   - You should see all the public fields in the Inspector

2. **Assign References**
   Fill in all the references in the Inspector:

   **References:**
   - Animator: Drag your AMASSMotionPlayer GameObject here

   **UI Elements - Playback Controls:**
   - Play Pause Button: PlayPauseButton
   - Stop Button: StopButton
   - Play Pause Button Text: PlayPauseButton's child Text component

   **UI Elements - Mode Selection:**
   - Speed Mode Toggle: SpeedModeToggle
   - Duration Mode Toggle: DurationModeToggle
   - Current Mode Text: CurrentModeText

   **UI Elements - Speed Multiplier:**
   - Speed Slider: SpeedSlider
   - Speed Value Text: SpeedValueText
   - Speed Controls Panel: SpeedControlsPanel

   **UI Elements - Total Duration:**
   - Duration Slider: DurationSlider
   - Duration Value Text: DurationValueText
   - Duration Controls Panel: DurationControlsPanel

   **UI Elements - Info Display:**
   - Info Text: InfoText

3. **Connect Button Events (Optional - already handled in script)**
   If you want additional button callbacks:
   - Select ResetButton
   - In Button component, add OnClick event
   - Drag Canvas to the object field
   - Select Function: AnimationUIController → ResetAnimation()

## Step 4: Setup XR Interaction

### Option A: Using XR Interaction Toolkit

1. **Add XR Ray Interactor to Controllers**
   - Your XR Rig should already have Ray Interactors on the controllers
   - If not: Add Component → XR Ray Interactor to each controller

2. **Verify Canvas Settings**
   - Canvas must be in World Space
   - Canvas needs a Graphic Raycaster or Tracked Device Graphic Raycaster

### Option B: Using MRTK (if you prefer)

1. **Add Near/Far Interaction**
   - Canvas should work automatically with MRTK pointers
   - Ensure Canvas has a Graphic Raycaster

## Step 5: Position Canvas in Scene

**Recommended Positions:**

**Desktop/In Front of User:**
```
Position: (0, 1.5, 2)
Rotation: (0, 0, 0)
Scale: (0.001, 0.001, 0.001)
```

**Attached to Left Hand:**
```
Parent: Left Controller
Position: (0.1, 0.1, 0.2)
Rotation: (30, -30, 0)
Scale: (0.0005, 0.0005, 0.0005)
```

**Fixed in Scene (Near Character):**
```
Position: (1, 1.2, 0)
Rotation: (0, -90, 0)
Scale: (0.001, 0.001, 0.001)
```

## Step 6: Build and Test on Quest 3

1. **Build Settings**
   - File → Build Settings
   - Platform: Android
   - Add your scene
   - Click "Build and Run"

2. **Quest 3 Settings**
   - Ensure OpenXR is enabled
   - Meta Quest features enabled
   - Minimum API Level: Android 10 or higher

3. **Testing**
   - Put on Quest 3 headset
   - Use controller ray to point at UI
   - Pull trigger to interact with buttons and sliders
   - Test both Speed Multiplier and Total Duration modes

## Troubleshooting

### UI Not Visible
- Check Canvas is set to World Space
- Verify position is in front of camera
- Check scale is small enough (0.001)

### UI Not Interactable
- Ensure Canvas has Graphic Raycaster
- Verify XR Ray Interactors are on controllers
- Check UI elements have the correct event system

### Sliders Not Working
- Ensure sliders have correct min/max values
- Verify AnimationUIController script is attached
- Check all references are assigned in Inspector

### Text Not Showing
- Import TextMeshPro if not already done
- Replace standard Text with TextMeshPro components

## Advanced Tips

1. **Add Interpolation Toggle Button**
   ```csharp
   // Add a button and connect to:
   AnimationUIController.ToggleInterpolation()
   ```

2. **Make Canvas Follow User**
   Add a script to parent the canvas to the camera with smooth following

3. **Add Visual Feedback**
   - Change button colors on hover/press
   - Add sounds to button clicks
   - Animate panel transitions

4. **Multiple Animations**
   - Duplicate the UI setup
   - Assign different AMASSMotionPlayer instances
   - Control multiple characters independently

## Summary

You now have a VR-compatible UI that allows you to:
- ✅ Switch between Speed Multiplier and Total Duration modes
- ✅ Adjust speed with a slider (0.1x - 3.0x)
- ✅ Set total duration with a slider (1s - 30s)
- ✅ Play, Pause, Stop, and Reset animation
- ✅ View real-time animation information
- ✅ Interact using Quest 3 controllers

Enjoy controlling your SMPLX animations in VR!
