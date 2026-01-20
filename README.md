# Human Avatar in VR - Mixed Reality Project

A VR rhythm game for Meta Quest 3 that integrates high-quality animated human avatars as interactive performance elements. Players hit notes synchronized to music using VR controllers as virtual drumsticks while animated avatars perform choreographed dances on a virtual stage.

## Overview

This project demonstrates the practical integration of state-of-the-art parametric human avatar technology (SMPL-X, TADA) with motion capture data (AMASS, AIST++) into a fully interactive VR application running on standalone hardware.

### Key Features

- **Rhythm Gameplay**: Vertical scrolling rhythm game inspired by Para Para Paradise and Dance Dance Revolution
- **VR Drumming**: Use Meta Quest 3 controllers as virtual drumsticks to hit notes
- **Animated Avatars**: High-quality TADA-generated avatars performing synchronized dance animations
- **Scoring System**: Perfect/Good/Miss timing evaluation with combo tracking and leaderboards
- **Multiple Songs**: Two playable tracks with progressive difficulty

## Project Components

### 1. AMASS Motion Data Converter

We developed a Python converter (`AMASS_converter.py`) to convert AMASS motion capture data from NPZ format to JSON for Unity consumption.

```bash
# Convert a single NPZ file
python AMASS_converter.py path/to/motion.npz

# Batch convert entire directory
python AMASS_converter.py path/to/AMASS/dataset --batch
```

The converter extracts:
- Body poses (joint rotations)
- Root translation
- Shape parameters (betas)
- Hand poses (if available)
- Frame rate and timing information

### 2. Real-Time SMPL-X Animation (Sandbox)

Initial approach for animating SMPL-X models in real-time:
- `SMPLXAnimator.cs` - Loads and plays JSON motion data with frame interpolation
- `SMPLX.cs` - Core SMPL-X body model implementation with blend shapes
- Sandbox scene for interactive motion sequence and texture switching

**Performance Challenge**: Real-time computation caused frame drops below 72 FPS on Meta Quest 3, motivating the precomputation approach.

### 3. Precomputed Avatar Animation Pipeline

To achieve stable VR performance, we developed an offline precomputation pipeline:

```
TADA pre-trained models  ─┐
                          ├─► Animation Script ─► Mesh Sequences ─► Export Script ─► FBX Files
AIST++ motion data       ─┘
```

**Pipeline Steps**:
1. **Mesh Sequence Generation**: Modified TADA animation script generates per-frame OBJ files
2. **FBX Consolidation**: Blender Python script consolidates meshes into single FBX using shape keys
3. **Unity Import**: FBX files import directly into Unity with baked animations

This approach trades runtime flexibility for guaranteed 72+ FPS on standalone VR hardware.

### 4. VR Rhythm Game

The main application featuring:
- **Note Spawning**: MIDI files parsed to generate rhythm game tracks
- **Hit Detection**: Timing-based scoring (Perfect, Good, Miss)
- **Combo System**: Consecutive hit tracking with score multipliers
- **Leaderboard**: Persistent top-10 high score storage
- **Virtual Stage**: Concert environment with animated avatar performers

## Project Structure

```
project/
├── AMASS_converter.py              # Python: AMASS NPZ to JSON converter
├── Mixed_Reality_Project_Report.pdf
├── Assets/
│   ├── Scripts/
│   │   ├── SMPLXAnimator.cs        # AMASS motion player (sandbox)
│   │   ├── AnimationController.cs  # Animation management (sandbox)
│   │   ├── MaterialController.cs   # Texture management (sandbox)
│   │   ├── GameLogic/
│   │   │   ├── MidiParser.cs       # MIDI file parsing
│   │   │   ├── MidiNoteSpawner.cs  # Note generation
│   │   │   ├── ButtonBasedNoteInputDetector.cs
│   │   │   └── HitFeedbackManager.cs
│   │   ├── Managers/
│   │   │   ├── GameManager.cs      # Game state management
│   │   │   └── ScoreManager.cs     # Leaderboard system
│   │   └── UI/
│   │       ├── RadialSelectionJoystick.cs  # VR menu interaction (sandbox)
│   │       ├── LeaderboardDisplay.cs
│   │       └── ResultsScreen.cs
│   ├── SMPLX/
│   │   ├── Scripts/
│   │   │   └── SMPLX.cs            # Core SMPL-X body model
│   │   ├── Models/
│   │   └── Prefabs/
│   ├── Animations/
│   │   └── AMASS/                  # Converted motion data (JSON)
│   ├── Audio/Songs/                # MIDI music files
│   ├── Scenes/
│   └── XR/                         # XR/VR configuration
└── Packages/
```

## Technologies & Datasets

### Parametric Human Models
- **[SMPL-X](https://smpl-x.is.tue.mpg.de/)**: Expressive body model with hands and face
- **[TADA](https://github.com/TingtingLiao/TADA)**: Text-to-Animatable Digital Avatars for high-quality textured meshes

### Motion Capture Datasets
- **[AMASS](https://amass.is.tue.mpg.de/)**: Archive of Motion Capture as Surface Shapes - unified motion capture database
- **[AIST++](https://google.github.io/aistplusplus_dataset/)**: Large-scale dance motion dataset with SMPL-compatible data

### Development Tools
- **Unity 2022.3** with XR Interaction Toolkit
- **Meta Quest 3** standalone VR headset
- **Blender** (headless) for FBX export automation
- **Python** for data conversion and preprocessing

## Requirements

### For Running the VR Game
- Meta Quest 3 headset
- Unity 2022.3 LTS or later

### For Motion Data Conversion
- Python 3.8+
- NumPy

```bash
pip install numpy
```

### For Avatar Precomputation (Optional)
- CUDA-capable GPU
- PyTorch
- Blender 3.x with Python API
- Access to TADA and AIST++ datasets

## Building for Meta Quest 3

1. Open the project in Unity 2022.3+
2. Switch platform to Android (File > Build Settings)
3. Configure XR Plugin Management for Oculus
4. Build and deploy to Quest 3

## User Study Results

We conducted a user study with 14 participants:

| Metric | Mean | Median |
|--------|------|--------|
| Ergonomics | 3.57/5 | 4/5 |
| Avatar Quality | 4.64/5 | 5/5 |
| UI Smoothness | 3.93/5 | 4/5 |

All participants reported enjoying the game, with avatar animation quality receiving particularly high ratings.

## Known Limitations

- Animation loops (10-20 seconds) have visible discontinuities at transition points
- Virtual drum positions may require adjustment for different user heights
- Precomputed animations cannot be modified at runtime

## Team

- **Yuxuan Liu** - ETH Zurich (yuxliu@student.ethz.ch)
- **Sofia d'Atri** - ETH Zurich (sdatri@student.ethz.ch)
- **Xinyuan Li** - ETH Zurich (xinyuli@student.ethz.ch)
- **Chang-Yon Ahn** - ETH Zurich (ahncha@student.ethz.ch)

## Acknowledgements

We thank our supervisor **Vanessa Sklyarova** for guidance and technical support, and the Mixed Reality teaching team at ETH Zurich for providing computational resources and infrastructure.

## References

1. Li et al., "Learn to Dance with AIST++: Music Conditioned 3D Dance Generation", 2021
2. Liao et al., "TADA! Text to Animatable Digital Avatars", ArXiv 2023
3. Loper et al., "SMPL: A Skinned Multi-Person Linear Model", SIGGRAPH Asia 2015
4. Mahmood et al., "AMASS: Archive of Motion Capture as Surface Shapes", ICCV 2019
5. Pavlakos et al., "Expressive Body Capture: 3D Hands, Face, and Body from a Single Image", CVPR 2019
6. Tsuchida et al., "AIST Dance Video Database", ISMIR 2019

## License

This project was developed as part of the Mixed Reality course at ETH Zurich.
