# Complete VR Animation Control UI Setup for Quest 3
## Step-by-Step Guide Using XR UI Canvas

This guide will walk you through creating a VR-ready UI control panel for your SMPLX animation system on Quest 3.

---

## Part 1: Create the XR Canvas

### Step 1.1: Create XR UI Canvas
1. In Unity, go to **Hierarchy** window
2. Right-click in empty space
3. Select **XR → UI Canvas*0
4. Rename it to `AnimationControlPanel`

**Result:** You now have a Canvas with:
- Canvas component (already set to World Space)
- Canvas Scaler
- Tracked Device Graphic Raycaster (XR-optimized)

### Step 1.2: Configure Canvas Transform
Select `AnimationControlPanel` in Hierarchy, then in Inspector:

**Rect Transform:**
- Position: X: `0`, Y: `1.5`, Z: `2`
- Rotation: X: `0`, Y: `0`, Z: `0`
- Scale: X: `0.001`, Y: `0.001`, Z: `0.001`
- Width: `800`
- Height: `1000`

**Why these values?**
- Position (0, 1.5, 2) = 1.5m high, 2m in front of spawn point
- Scale (0.001) = Makes large canvas readable at distance
- Size (800x1000) = Good aspect ratio for VR panels

### Step 1.3: Verify Canvas Settings
In the **Canvas** component:
- Render Mode: `World Space` ✅
- Event Camera: Leave empty (will auto-assign)
- Sorting Layer: `Default`

**Do NOT change the Render Mode** - it must stay World Space for VR!

---

## Part 2: Build the UI Hierarchy

We'll build this structure:
```
AnimationControlPanel (Canvas)
├── BackgroundPanel
│   ├── TitleText
│   ├── ModePanel
│   │   ├── SpeedModeToggle
│   │   └── DurationModeToggle
│   ├── SpeedControlsPanel
│   │   ├── SpeedLabel
│   │   ├── SpeedValueText
│   │   └── SpeedSlider
│   ├── DurationControlsPanel
│   │   ├── DurationLabel
│   │   ├── DurationValueText
│   │   └── DurationSlider
│   ├── ButtonsPanel
│   │   ├── PlayPauseButton
│   │   ├── StopButton
│   │   └── ResetButton
│   └── InfoPanel
│       ├── InfoText
│       └── CurrentModeText
```

### Step 2.1: Create Background Panel
1. Right-click `AnimationControlPanel` → **UI → Panel**
2. Rename to `BackgroundPanel`
3. In **Rect Transform**:
   - Click the **Anchor Presets** button (top-left square icon)
   - Hold **Alt + Shift** and click **stretch-stretch** (bottom-right option)
   - Left: `10`, Right: `10`, Top: `10`, Bottom: `10`
4. In **Image** component:
   - Color: R: `0`, G: `0`, B: `0`, A: `220`

**Result:** Dark semi-transparent background filling the canvas

---

## Part 3: Create Title

### Step 3.1: Add Title Text
1. Right-click `BackgroundPanel` → **UI → Text - TextMeshPro**
2. If prompted to "Import TMP Essentials", click **Import TMP Essentials** and wait
3. Rename to `TitleText`
4. In **Rect Transform**:
   - Anchor Preset: **Top-Center** (top middle)
   - Pos X: `0`, Pos Y: `-50`
   - Width: `700`, Height: `80`
5. In **TextMeshPro - Text (UI)** component:
   - Text: `Animation Control`
   - Font Size: `60`
   - Alignment: **Center** (horizontal and vertical)
   - Color: White (255, 255, 255, 255)

---

## Part 4: Create Mode Selection Panel

### Step 4.1: Create Mode Panel
1. Right-click `BackgroundPanel` → **UI → Panel**
2. Rename to `ModePanel`
3. In **Rect Transform**:
   - Anchor: **Top-Center**
   - Pos X: `0`, Pos Y: `-150`
   - Width: `700`, Height: `100`
4. In **Image** component:
   - Color: R: `40`, G: `40`, B: `40`, A: `255` (dark gray)

### Step 4.2: Add Toggle Group Component
1. Select `ModePanel`
2. Click **Add Component** → search for `Toggle Group`
3. In **Toggle Group** component:
   - Uncheck **Allow Switch Off** (forces one toggle always selected)

### Step 4.3: Create Speed Mode Toggle
1. Right-click `ModePanel` → **UI → Toggle**
2. Rename to `SpeedModeToggle`
3. In **Rect Transform**:
   - Anchor: **Left-Center** (middle left)
   - Pivot: X: `0`, Y: `0.5`
   - Pos X: `30`, Pos Y: `0`
   - Width: `300`, Height: `60`
4. In **Toggle** component:
   - Check **Is On** (default selected)
   - Group: **Drag ModePanel here** from Hierarchy
5. Expand `SpeedModeToggle` in Hierarchy
6. Select the **Label** child object
7. In **TextMeshPro** component:
   - Text: `Speed Multiplier`
   - Font Size: `28`
   - Color: White

### Step 4.4: Create Duration Mode Toggle
1. Right-click `ModePanel` → **UI → Toggle**
2. Rename to `DurationModeToggle`
3. In **Rect Transform**:
   - Anchor: **Right-Center** (middle right)
   - Pivot: X: `1`, Y: `0.5`
   - Pos X: `-30`, Pos Y: `0`
   - Width: `300`, Height: `60`
4. In **Toggle** component:
   - Uncheck **Is On**
   - Group: **Drag ModePanel here**
5. Expand `DurationModeToggle`
6. Select **Label** child
7. In **TextMeshPro**:
   - Text: `Total Duration`
   - Font Size: `28`
   - Color: White

---

## Part 5: Create Speed Controls Panel

### Step 5.1: Create Speed Panel Container
1. Right-click `BackgroundPanel` → **UI → Panel**
2. Rename to `SpeedControlsPanel`
3. In **Rect Transform**:
   - Anchor: **Top-Center**
   - Pos X: `0`, Pos Y: `-280`
   - Width: `700`, Height: `140`
4. In **Image** component:
   - Color: R: `30`, G: `30`, B: `50`, A: `255` (dark blue-gray)

### Step 5.2: Add Speed Label
1. Right-click `SpeedControlsPanel` → **UI → Text - TextMeshPro**
2. Rename to `SpeedLabel`
3. In **Rect Transform**:
   - Anchor: **Top-Left**
   - Pos X: `20`, Pos Y: `-20`
   - Width: `400`, Height: `40`
4. In **TextMeshPro**:
   - Text: `Speed Multiplier:`
   - Font Size: `32`
   - Alignment: **Left-Center**

### Step 5.3: Add Speed Value Display
1. Right-click `SpeedControlsPanel` → **UI → Text - TextMeshPro**
2. Rename to `SpeedValueText`
3. In **Rect Transform**:
   - Anchor: **Top-Right**
   - Pos X: `-20`, Pos Y: `-20`
   - Width: `200`, Height: `40`
4. In **TextMeshPro**:
   - Text: `1.00x`
   - Font Size: `36`
   - Alignment: **Right-Center**
   - Color: Yellow (255, 255, 100, 255)

### Step 5.4: Add Speed Slider
1. Right-click `SpeedControlsPanel` → **UI → Slider**
2. Rename to `SpeedSlider`
3. In **Rect Transform**:
   - Anchor: **Top-Center**
   - Pos X: `0`, Pos Y: `-90`
   - Width: `650`, Height: `30`
4. In **Slider** component:
   - Min Value: `0.1`
   - Max Value: `3`
   - Value: `1`
   - **Uncheck** Whole Numbers
5. Expand `SpeedSlider` → Select **Fill**
6. In **Image** component:
   - Color: Cyan (0, 200, 255, 255)

---

## Part 6: Create Duration Controls Panel

### Step 6.1: Create Duration Panel Container
1. Right-click `BackgroundPanel` → **UI → Panel**
2. Rename to `DurationControlsPanel`
3. In **Rect Transform**:
   - Anchor: **Top-Center**
   - Pos X: `0`, Pos Y: `-280` (same Y as SpeedControlsPanel)
   - Width: `700`, Height: `140`
4. In **Image** component:
   - Color: R: `50`, G: `30`, B: `50`, A: `255` (dark purple-gray)

**Note:** This panel will overlap SpeedControlsPanel - that's correct! The script will toggle visibility.

### Step 6.2: Add Duration Label
1. Right-click `DurationControlsPanel` → **UI → Text - TextMeshPro**
2. Rename to `DurationLabel`
3. In **Rect Transform**:
   - Anchor: **Top-Left**
   - Pos X: `20`, Pos Y: `-20`
   - Width: `500`, Height: `40`
4. In **TextMeshPro**:
   - Text: `Total Duration (seconds):`
   - Font Size: `32`
   - Alignment: **Left-Center**

### Step 6.3: Add Duration Value Display
1. Right-click `DurationControlsPanel` → **UI → Text - TextMeshPro**
2. Rename to `DurationValueText`
3. In **Rect Transform**:
   - Anchor: **Top-Right**
   - Pos X: `-20`, Pos Y: `-20`
   - Width: `200`, Height: `40`
4. In **TextMeshPro**:
   - Text: `5.00s`
   - Font Size: `36`
   - Alignment: **Right-Center**
   - Color: Yellow (255, 255, 100, 255)

### Step 6.4: Add Duration Slider
1. Right-click `DurationControlsPanel` → **UI → Slider**
2. Rename to `DurationSlider`
3. In **Rect Transform**:
   - Anchor: **Top-Center**
   - Pos X: `0`, Pos Y: `-90`
   - Width: `650`, Height: `30`
4. In **Slider** component:
   - Min Value: `1`
   - Max Value: `30`
   - Value: `5`
   - **Uncheck** Whole Numbers
5. Expand `DurationSlider` → Select **Fill**
6. In **Image** component:
   - Color: Magenta (255, 0, 255, 255)

---

## Part 7: Create Playback Buttons

### Step 7.1: Create Buttons Panel
1. Right-click `BackgroundPanel` → **UI → Panel**
2. Rename to `ButtonsPanel`
3. In **Rect Transform**:
   - Anchor: **Top-Center**
   - Pos X: `0`, Pos Y: `-450`
   - Width: `700`, Height: `100`
4. In **Image** component:
   - Color: R: `40`, G: `40`, B: `40`, A: `255`

### Step 7.2: Create Play/Pause Button
1. Right-click `ButtonsPanel` → **UI → Button - TextMeshPro**
2. Rename to `PlayPauseButton`
3. In **Rect Transform**:
   - Anchor: **Left-Center**
   - Pos X: `90`, Pos Y: `0`
   - Width: `180`, Height: `70`
4. In **Button** component:
   - Leave default settings for now (we'll connect in script)
5. Expand `PlayPauseButton` → Select **Text (TMP)** child
6. In **TextMeshPro**:
   - Text: `Play`
   - Font Size: `40`
   - Alignment: **Center**

### Step 7.3: Create Stop Button
1. Right-click `ButtonsPanel` → **UI → Button - TextMeshPro**
2. Rename to `StopButton`
3. In **Rect Transform**:
   - Anchor: **Center**
   - Pos X: `0`, Pos Y: `0`
   - Width: `180`, Height: `70`
4. Expand and select **Text (TMP)** child
5. In **TextMeshPro**:
   - Text: `Stop`
   - Font Size: `40`

### Step 7.4: Create Reset Button
1. Right-click `ButtonsPanel` → **UI → Button - TextMeshPro**
2. Rename to `ResetButton`
3. In **Rect Transform**:
   - Anchor: **Right-Center**
   - Pos X: `-90`, Pos Y: `0`
   - Width: `180`, Height: `70`
4. Expand and select **Text (TMP)** child
5. In **TextMeshPro**:
   - Text: `Reset`
   - Font Size: `40`

---

## Part 8: Create Info Display Panel

### Step 8.1: Create Info Panel
1. Right-click `BackgroundPanel` → **UI → Panel**
2. Rename to `InfoPanel`
3. In **Rect Transform**:
   - Anchor: **Top-Center**
   - Pos X: `0`, Pos Y: `-580`
   - Width: `700`, Height: `200`
4. In **Image** component:
   - Color: R: `20`, G: `50`, B: `20`, A: `255` (dark green)

### Step 8.2: Add Current Mode Text
1. Right-click `InfoPanel` → **UI → Text - TextMeshPro**
2. Rename to `CurrentModeText`
3. In **Rect Transform**:
   - Anchor: **Top-Center**
   - Pos X: `0`, Pos Y: `-20`
   - Width: `650`, Height: `40`
4. In **TextMeshPro**:
   - Text: `Mode: Speed Multiplier`
   - Font Size: `30`
   - Alignment: **Center**
   - Color: Cyan (0, 255, 255, 255)

### Step 8.3: Add Info Text Display
1. Right-click `InfoPanel` → **UI → Text - TextMeshPro**
2. Rename to `InfoText`
3. In **Rect Transform**:
   - Anchor: **Top-Left**
   - Pos X: `30`, Pos Y: `-70`
   - Width: `640`, Height: `120`
4. In **TextMeshPro**:
   - Text:
     ```
     Original: 0.00s
     Current: 0.00s
     Speed: 1.00x
     Interpolation: ON
     ```
   - Font Size: `28`
   - Alignment: **Left-Top**
   - Color: White
   - Enable **Auto Size** (check the box)

---

## Part 9: Connect the AnimationUIController Script

### Step 9.1: Add Script to Canvas
1. Select `AnimationControlPanel` (the root Canvas) in Hierarchy
2. In Inspector, click **Add Component**
3. Search for `AnimationUIController`
4. Click to add it

**If the script is not found:**
- Make sure `AnimationUIController.cs` is in `Assets/Scripts/` folder
- Wait for Unity to compile (check bottom-right corner)
- Try again

### Step 9.2: Assign All References

Now we need to drag and drop all the UI elements into the script's fields. This is the most important step!

Select `AnimationControlPanel`, then in the **AnimationUIController** component in Inspector:

#### **References Section:**

**Animator:**
- Click the circle icon next to the field
- Double-click your GameObject with the `AMASSMotionPlayer` component
- OR drag it from Hierarchy

#### **UI Elements - Playback Controls:**

**Play Pause Button:**
- Drag `PlayPauseButton` from Hierarchy → drop on this field

**Stop Button:**
- Drag `StopButton` from Hierarchy

**Play Pause Button Text:**
- Expand `PlayPauseButton` in Hierarchy
- Drag the **Text (TMP)** child → drop on this field

#### **UI Elements - Mode Selection:**

**Speed Mode Toggle:**
- Drag `SpeedModeToggle` from Hierarchy

**Duration Mode Toggle:**
- Drag `DurationModeToggle` from Hierarchy

**Current Mode Text:**
- Drag `CurrentModeText` from Hierarchy

#### **UI Elements - Speed Multiplier:**

**Speed Slider:**
- Drag `SpeedSlider` from Hierarchy

**Speed Value Text:**
- Drag `SpeedValueText` from Hierarchy

**Speed Controls Panel:**
- Drag `SpeedControlsPanel` from Hierarchy

#### **UI Elements - Total Duration:**

**Duration Slider:**
- Drag `DurationSlider` from Hierarchy

**Duration Value Text:**
- Drag `DurationValueText` from Hierarchy

**Duration Controls Panel:**
- Drag `DurationControlsPanel` from Hierarchy

#### **UI Elements - Info Display:**

**Info Text:**
- Drag `InfoText` from Hierarchy

#### **Settings Section:**

These have default values, but you can adjust:
- Min Speed: `0.1` (minimum speed multiplier)
- Max Speed: `3.0` (maximum speed multiplier)
- Min Duration: `1.0` (minimum animation duration)
- Max Duration: `30.0` (maximum animation duration)

### Step 9.3: Verify All References
Go through the entire component and make sure **NO field says "None"** except for the Settings section which has numbers.

**Common mistake:** Forgetting to assign the Animator reference!

---

## Part 10: Add Extra Button Functionality (Optional)

If you want the Reset button to work:

1. Select `ResetButton` in Hierarchy
2. In Inspector, find the **Button** component
3. Scroll down to **On Click ()** event list
4. Click the **+** button to add a new event
5. Drag `AnimationControlPanel` (the Canvas) into the object field
6. Click the function dropdown: **AnimationUIController → ResetAnimation()**

Repeat for Toggle Interpolation if you want to add that button later.

---

## Part 11: Test in Unity Editor

### Step 11.1: Enter Play Mode
1. Make sure your scene has:
   - XR Origin (Camera Rig)
   - Your SMPLX character with AMASSMotionPlayer component
   - Motion data assigned
2. Click **Play** button in Unity

### Step 11.2: Test UI (Mouse in Editor)
- Click the toggles - panels should switch
- Move the sliders - values should update
- Click Play - animation should start
- The info text should update in real-time

### Step 11.3: Check for Errors
- Open **Console** window (Window → General → Console)
- Look for any red error messages
- Common issues:
  - Missing references → Go back to Step 9.2
  - Motion data not loaded → Check AMASSMotionPlayer has JSON file assigned

---

## Part 12: Position Canvas for VR

Before building, adjust the canvas position for your preference:

### Option A: Floating in Front (Default)
```
Position: (0, 1.5, 2)
Rotation: (0, 0, 0)
Scale: (0.001, 0.001, 0.001)
```
Panel floats 2 meters in front of spawn point, at eye level.

### Option B: Attached to Left Wrist
1. In Hierarchy, find your **XR Origin → Camera Offset → LeftHand Controller**
2. Drag `AnimationControlPanel` onto **LeftHand Controller** to make it a child
3. Set transform:
   ```
   Position: (0.05, 0.05, 0.15)
   Rotation: (45, -20, 0)
   Scale: (0.0005, 0.0005, 0.0005)
   ```
Panel follows your left hand like a watch.

### Option C: Next to Character
```
Position: (1.5, 1.2, 0)
Rotation: (0, -90, 0)
Scale: (0.001, 0.001, 0.001)
```
Panel positioned to the right of spawn point, rotated to face center.

---

## Part 13: Build for Quest 3

### Step 13.1: Verify Build Settings
1. **File → Build Settings**
2. Platform: **Android** (should be selected)
   - If not, select Android and click **Switch Platform**
3. Click **Add Open Scenes** to add your current scene
4. Texture Compression: **ASTC**

### Step 13.2: Player Settings
Click **Player Settings** button in Build Settings window

**Other Settings:**
- Color Space: **Linear**
- Auto Graphics API: **Unchecked**
- Graphics APIs: **OpenGLES3** and **Vulkan**
- Minimum API Level: **Android 10.0**
- Target API Level: **Automatic (highest installed)**

**XR Plug-in Management:**
- OpenXR: **Checked** ✅
- Oculus: Can be unchecked (using OpenXR instead)

**OpenXR Settings:**
- Interaction Profiles: **Oculus Touch Controller Profile** enabled
- Render Mode: **Multi-pass** or **Single Pass Instanced**

### Step 13.3: Connect Quest 3
1. Put on Quest 3 headset
2. Enable **Developer Mode**:
   - Open Meta Quest app on phone
   - Go to Menu → Devices → Headset Settings
   - Enable Developer Mode
3. Connect Quest 3 to PC via USB-C cable
4. Put on headset, you should see prompt to **Allow USB Debugging** → Click **Always Allow**

### Step 13.4: Build and Run
1. In Unity Build Settings window
2. Click **Build and Run**
3. Create a new folder called `Builds` when prompted
4. Save as `AnimationControl.apk`
5. Wait for build to complete (2-5 minutes)
6. App will automatically launch on Quest 3

---

## Part 14: Test on Quest 3

### Step 14.1: Basic Interaction
1. Put on Quest 3 headset
2. Look for the UI panel in front of you
3. Point your controller at the UI (you'll see a ray/line)
4. Pull **trigger** to click buttons
5. Hold **trigger** on sliders and move controller to drag

### Step 14.2: Test All Features

**Test Mode Switching:**
1. Click **Speed Multiplier** toggle
2. Verify you see the blue panel with Speed slider
3. Click **Total Duration** toggle
4. Verify panel switches to purple Duration slider

**Test Speed Multiplier Mode:**
1. Select Speed Multiplier mode
2. Move speed slider (0.1x to 3.0x)
3. Click Play
4. Watch animation speed change in real-time
5. Try 0.5x (slow), 1.0x (normal), 2.0x (fast)

**Test Total Duration Mode:**
1. Select Total Duration mode
2. Set slider to 10 seconds
3. Click Play
4. Animation should complete in exactly 10 seconds
5. Try different values: 5s, 15s, 20s

**Test Playback Controls:**
1. Click **Play** → animation starts, button changes to "Pause"
2. Click **Pause** → animation pauses
3. Click **Play** again → resumes from where it paused
4. Click **Stop** → animation stops and resets to frame 0
5. Click **Reset** → goes back to first frame

**Test Info Display:**
- Watch the info panel update in real-time
- Original duration should stay constant
- Current duration changes based on your settings
- Speed value updates automatically

### Step 14.3: Troubleshooting in VR

**UI not visible:**
- Look around, it might be behind you
- Check position in Unity: should be (0, 1.5, 2)

**Can't click UI:**
- Make sure ray from controller hits the panel
- Try pointing more directly at buttons
- Check if Tracked Device Graphic Raycaster is on Canvas

**Sliders don't work:**
- Hold trigger down while moving controller
- Move controller side-to-side (not forward/back)

**Animation doesn't change:**
- Check AMASSMotionPlayer has motion data
- Verify Animator reference is assigned in UI controller
- Check Console for errors

**UI is too big/small:**
- Adjust Canvas Scale (0.0005 = smaller, 0.002 = bigger)

---

## Part 15: Fine-Tuning (Optional)

### Make UI Follow Your Gaze
1. Create new script `FollowCamera.cs`:
```csharp
using UnityEngine;

public class FollowCamera : MonoBehaviour
{
    public Transform cameraTransform;
    public float smoothSpeed = 5f;
    public Vector3 offset = new Vector3(0, 0, 2);

    void Update()
    {
        if (cameraTransform == null) return;

        Vector3 targetPosition = cameraTransform.position + cameraTransform.forward * offset.z + cameraTransform.up * offset.y;
        transform.position = Vector3.Lerp(transform.position, targetPosition, smoothSpeed * Time.deltaTime);
        transform.LookAt(cameraTransform);
    }
}
```

2. Attach to Canvas
3. Assign Main Camera to cameraTransform

### Adjust Slider Ranges
Select `AnimationControlPanel`, in `AnimationUIController`:
- Min Speed: Set lower for super slow-mo (e.g., 0.01)
- Max Speed: Set higher for fast playback (e.g., 5.0)
- Min Duration: Shorter animations (e.g., 0.5)
- Max Duration: Longer animations (e.g., 60.0)

### Change UI Colors
Customize panel colors for personal preference or better visibility:
- BackgroundPanel: Darker for less distraction
- SpeedControlsPanel: Blue theme for "speed"
- DurationControlsPanel: Purple theme for "time"
- InfoPanel: Green theme for "info"

### Add Sound Effects
1. Add **Audio Source** to each button
2. Assign click sound clips
3. Play on button press for better feedback

---

## Summary Checklist

Before building, verify:

- ✅ XR UI Canvas created with correct transform
- ✅ All UI elements created according to hierarchy
- ✅ AnimationUIController script added to Canvas
- ✅ ALL script references assigned (no "None" fields)
- ✅ Animator reference points to AMASSMotionPlayer
- ✅ Toggles connected to Toggle Group
- ✅ Motion data assigned to AMASSMotionPlayer
- ✅ Build settings configured for Android/Quest 3
- ✅ Quest 3 in developer mode and connected

---

## Quick Reference: Key Values

**Canvas Transform:**
```
Position: (0, 1.5, 2)
Scale: (0.001, 0.001, 0.001)
Size: 800 x 1000
```

**Panel Y Positions:**
```
Title: -50
Mode Panel: -150
Speed/Duration Panel: -280
Buttons Panel: -450
Info Panel: -580
```

**Slider Ranges:**
```
Speed: 0.1 to 3.0
Duration: 1.0 to 30.0
```

**Colors:**
```
Background: (0, 0, 0, 220)
Mode Panel: (40, 40, 40, 255)
Speed Panel: (30, 30, 50, 255) - Blue
Duration Panel: (50, 30, 50, 255) - Purple
Buttons Panel: (40, 40, 40, 255)
Info Panel: (20, 50, 20, 255) - Green
```

---

## Congratulations! 🎉

You now have a fully functional VR animation control panel for Quest 3!

**You can now:**
- ✅ Control animation playback in VR
- ✅ Switch between Speed and Duration modes
- ✅ Adjust speed from 0.1x to 3.0x
- ✅ Set exact animation duration
- ✅ View real-time animation info
- ✅ Interact naturally with Quest 3 controllers

Enjoy animating in VR!
