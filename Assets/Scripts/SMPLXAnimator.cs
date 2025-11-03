using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public class AMASSMotionPlayer : MonoBehaviour
{
    [Header("SMPL-X Model")]
    [Tooltip("Root transform of your SMPL-X model")]
    public Transform smplxRoot;
    [Tooltip("SMPLX component for ground snapping and model operations")]
    public SMPLX smplxComponent;

    [Header("Motion Data")]
    [Tooltip("JSON file converted from AMASS .npz")]
    public TextAsset motionJsonFile;

    [Header("Playback Settings")]
    public bool playOnStart = true;
    public bool loop = true;

    public enum PlaybackMode { SpeedMultiplier, TotalDuration }
    [Tooltip("Control playback using speed multiplier or total duration")]
    public PlaybackMode playbackMode = PlaybackMode.SpeedMultiplier;

    [Range(0.1f, 3f)]
    [Tooltip("Speed multiplier (only used in SpeedMultiplier mode)")]
    public float speedMultiplier = 1.0f;

    [Tooltip("Total duration in seconds (only used in TotalDuration mode)")]
    public float totalDuration = 5.0f;

    [Header("Animation Options")]
    [Tooltip("Animate hand poses (if available in data)")]
    public bool animateHands = false;
    [Tooltip("Apply root translation (body movement in space)")]
    public bool applyTranslation = true;
    [Tooltip("Apply root rotation")]
    public bool applyRootRotation = true;
    [Tooltip("Automatically snap model feet to ground plane when animation starts")]
    public bool autoSnapToGround = true;
    [Tooltip("Use interpolation between frames for smoother animation")]
    public bool useInterpolation = true;

    [Header("Debug")]
    public bool showDebugInfo = true;
    public bool showGizmos = false;

    private MotionDataParsed motionData;
    private Dictionary<string, Transform> jointMap;
    private int currentFrame = 0;
    private float frameTimer = 0f;
    private float frameDuration;
    private bool isPlaying = false;
    private Vector3 initPelvisPosition = Vector3.zero;
    private float currentFrameTime = 0f; // Continuous time tracking for interpolation

    // Public property to check playing state
    public bool IsPlaying => isPlaying;

    // SMPL-X body joint names with left/right SWAPPED for Unity compatibility
    // Array index matches AMASS data index, but names are swapped left<->right
    private readonly string[] BODY_JOINT_NAMES = new string[]
    {
        "pelvis",           // 0 - Root
        "left_hip",         // 1
        "right_hip",        // 2
        "spine1",           // 3
        "left_knee",        // 4
        "right_knee",       // 5
        "spine2",           // 6
        "left_ankle",       // 7
        "right_ankle",      // 8
        "spine3",           // 9
        "left_foot",        // 10
        "right_foot",       // 11
        "neck",             // 12
        "left_collar",      // 13
        "right_collar",     // 14
        "head",             // 15
        "left_shoulder",    // 16
        "right_shoulder",   // 17
        "left_elbow",       // 18
        "right_elbow",      // 19
        "left_wrist",       // 20
        "right_wrist"       // 21
    };

    // SMPL-X hand joint names (15 joints per hand) - REVERSED ORDER
    private readonly string[] LEFT_HAND_JOINT_NAMES = new string[]
    {
        "left_index1", "left_index2", "left_index3",
        "left_middle1", "left_middle2", "left_middle3",
        "left_pinky1", "left_pinky2", "left_pinky3",
        "left_ring1", "left_ring2", "left_ring3",
        "left_thumb1", "left_thumb2", "left_thumb3"
    };

    private readonly string[] RIGHT_HAND_JOINT_NAMES = new string[]
    {
        "right_index1", "right_index2", "right_index3",
        "right_middle1", "right_middle2", "right_middle3",
        "right_pinky1", "right_pinky2", "right_pinky3",
        "right_ring1", "right_ring2", "right_ring3",
        "right_thumb1", "right_thumb2", "right_thumb3"
    };

    // Helper class for parsing the JSON properly
    [System.Serializable]
    public class MotionDataParsed
    {
        public float fps;
        public int num_frames;
        public float[][] global_orient;
        public float[][] body_pose;
        public float[][] trans;
        public float[][] left_hand_pose;
        public float[][] right_hand_pose;
        public string gender;
    }

    void Start()
    {
        if (smplxRoot == null)
        {
            Debug.LogError("SMPL-X root not assigned!");
            return;
        }

        if (motionJsonFile != null)
        {
            LoadMotionData(motionJsonFile.text);

            if (playOnStart && motionData != null)
            {
                Play();
            }
        }
        else
        {
            Debug.LogWarning("No motion JSON file assigned!");
        }
    }

    public void LoadMotionData(string jsonContent)
    {
        try
        {
            // Parse JSON manually since Unity's JsonUtility doesn't handle nested arrays well
            motionData = ParseMotionJson(jsonContent);

            if (motionData == null)
            {
                Debug.LogError("Failed to parse motion JSON!");
                return;
            }

            frameDuration = 1.0f / motionData.fps;

            // Set default totalDuration to original duration if not already set or if it's the default value
            float originalDuration = motionData.num_frames / motionData.fps;
            if (totalDuration == 5.0f || totalDuration <= 0f) // Check if it's still at default or invalid
            {
                totalDuration = originalDuration;
            }

            // Build joint mapping
            BuildJointMap();

            // Verify we found the necessary joints
            int foundBodyJoints = 0;
            foreach (var joint in BODY_JOINT_NAMES)
            {
                if (jointMap.ContainsKey(joint) && jointMap[joint] != null)
                    foundBodyJoints++;
            }

            Debug.Log($"=== AMASS Motion Loaded ===");
            Debug.Log($"Frames: {motionData.num_frames}");
            Debug.Log($"FPS: {motionData.fps}");
            Debug.Log($"Duration: {originalDuration:F2}s");
            Debug.Log($"Gender: {motionData.gender}");
            Debug.Log($"Body joints found: {foundBodyJoints}/{BODY_JOINT_NAMES.Length}");
            Debug.Log($"Has hand data: {motionData.left_hand_pose != null && motionData.left_hand_pose.Length > 0}");

            if (foundBodyJoints < BODY_JOINT_NAMES.Length)
            {
                Debug.LogWarning($"Only found {foundBodyJoints}/{BODY_JOINT_NAMES.Length} body joints. Check your SMPL-X rig joint names!");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to load motion data: {e.Message}\n{e.StackTrace}");
        }
    }

    // Manual JSON parsing to handle nested arrays properly
    private MotionDataParsed ParseMotionJson(string json)
    {
        var data = new MotionDataParsed();

        // Use MiniJSON or SimpleJSON if available, or parse manually
        // For now, using a simple string-based parser
        var dict = MiniJSON.Json.Deserialize(json) as Dictionary<string, object>;

        if (dict == null)
        {
            Debug.LogError("Failed to parse JSON");
            return null;
        }

        data.fps = System.Convert.ToSingle(dict["fps"]);
        data.num_frames = System.Convert.ToInt32(dict["num_frames"]);
        data.gender = dict["gender"] as string;

        data.global_orient = ParseFloatArray2D(dict["global_orient"] as List<object>);
        data.body_pose = ParseFloatArray2D(dict["body_pose"] as List<object>);
        data.trans = ParseFloatArray2D(dict["trans"] as List<object>);

        if (dict.ContainsKey("left_hand_pose") && dict["left_hand_pose"] != null)
            data.left_hand_pose = ParseFloatArray2D(dict["left_hand_pose"] as List<object>);

        if (dict.ContainsKey("right_hand_pose") && dict["right_hand_pose"] != null)
            data.right_hand_pose = ParseFloatArray2D(dict["right_hand_pose"] as List<object>);

        return data;
    }

    private float[][] ParseFloatArray2D(List<object> list)
    {
        if (list == null) return null;

        float[][] result = new float[list.Count][];
        for (int i = 0; i < list.Count; i++)
        {
            var innerList = list[i] as List<object>;
            if (innerList != null)
            {
                result[i] = new float[innerList.Count];
                for (int j = 0; j < innerList.Count; j++)
                {
                    result[i][j] = System.Convert.ToSingle(innerList[j]);
                }
            }
        }
        return result;
    }

    void BuildJointMap()
    {
        jointMap = new Dictionary<string, Transform>();

        // Map body joints
        foreach (string jointName in BODY_JOINT_NAMES)
        {
            Transform joint = FindDeepChild(smplxRoot, jointName);
            if (joint != null)
            {
                jointMap[jointName] = joint;
                if (jointName == "pelvis")
                {
                    initPelvisPosition = joint.localPosition;
                    initPelvisPosition.x = -initPelvisPosition.x; // Invert X for Unity coordinate system

                }
            }
            else
            {
                Debug.LogWarning($"Body joint not found: {jointName}");
            }
        }

        // Map hand joints if we're animating hands
        if (animateHands)
        {
            foreach (string jointName in LEFT_HAND_JOINT_NAMES)
            {
                Transform joint = FindDeepChild(smplxRoot, jointName);
                if (joint != null)
                    jointMap[jointName] = joint;
            }

            foreach (string jointName in RIGHT_HAND_JOINT_NAMES)
            {
                Transform joint = FindDeepChild(smplxRoot, jointName);
                if (joint != null)
                    jointMap[jointName] = joint;
            }
        }
    }

    public void Play()
    {
        if (motionData == null)
        {
            Debug.LogError("No motion data loaded!");
            return;
        }

        isPlaying = true;
        currentFrame = 0;
        frameTimer = 0f;
        currentFrameTime = 0f;

        // Snap to ground if enabled and component is available
        if (autoSnapToGround && smplxComponent != null)
        {
            // Apply first frame before snapping to ensure proper positioning
            ApplyFrame(0);
            smplxComponent.SnapToGroundPlane();
        }
    }

    public void Pause()
    {
        isPlaying = false;
    }

    public void Stop()
    {
        isPlaying = false;
        currentFrame = 0;
        frameTimer = 0f;
        currentFrameTime = 0f;
    }

    public void SetFrame(int frame)
    {
        if (motionData == null) return;
        currentFrame = Mathf.Clamp(frame, 0, motionData.num_frames - 1);
        currentFrameTime = currentFrame;
        ApplyFrame(currentFrame);
    }

    public void SnapToGround()
    {
        if (smplxComponent != null)
        {
            smplxComponent.SnapToGroundPlane();
        }
        else
        {
            Debug.LogWarning("SMPLX component not assigned! Cannot snap to ground.");
        }
    }

    float GetEffectiveSpeed()
    {
        if (playbackMode == PlaybackMode.SpeedMultiplier)
        {
            return speedMultiplier;
        }
        else // PlaybackMode.TotalDuration
        {
            if (motionData == null || totalDuration <= 0.001f)
                return 1.0f;

            // Calculate original duration
            float originalDuration = motionData.num_frames / motionData.fps;

            // Calculate speed multiplier to achieve desired total duration
            // If totalDuration < originalDuration, speed up (multiplier > 1)
            // If totalDuration > originalDuration, slow down (multiplier < 1)
            return originalDuration / totalDuration;
        }
    }

    public float GetOriginalDuration()
    {
        if (motionData == null) return 0f;
        return motionData.num_frames / motionData.fps;
    }

    public float GetCurrentDuration()
    {
        if (motionData == null) return 0f;

        if (playbackMode == PlaybackMode.SpeedMultiplier)
        {
            return GetOriginalDuration() / speedMultiplier;
        }
        else
        {
            return totalDuration;
        }
    }

    void Update()
    {
        if (!isPlaying || motionData == null) return;

        // Calculate effective speed based on playback mode
        float effectiveSpeed = GetEffectiveSpeed();

        // Advance continuous time
        currentFrameTime += Time.deltaTime * effectiveSpeed * motionData.fps;

        // Handle looping
        if (currentFrameTime >= motionData.num_frames)
        {
            if (loop)
            {
                currentFrameTime = currentFrameTime % motionData.num_frames;
            }
            else
            {
                currentFrameTime = motionData.num_frames - 1;
                Stop();
                return;
            }
        }

        // Calculate current and next frame indices
        currentFrame = Mathf.FloorToInt(currentFrameTime);
        int nextFrame = currentFrame + 1;

        // Handle edge case for last frame
        if (nextFrame >= motionData.num_frames)
        {
            nextFrame = loop ? 0 : currentFrame;
        }

        // Calculate interpolation factor
        float t = currentFrameTime - currentFrame;

        // Apply frame with or without interpolation
        if (useInterpolation && nextFrame != currentFrame)
        {
            ApplyFrameInterpolated(currentFrame, nextFrame, t);
        }
        else
        {
            ApplyFrame(currentFrame);
        }
    }

    void ApplyFrame(int frameIndex)
    {
        if (frameIndex < 0 || frameIndex >= motionData.num_frames) return;

        // Apply global orientation (root rotation)
        if (applyRootRotation && motionData.global_orient != null && frameIndex < motionData.global_orient.Length)
        {
            Vector3 globalAxisAngle = new Vector3(
                motionData.global_orient[frameIndex][0],
                motionData.global_orient[frameIndex][1],
                motionData.global_orient[frameIndex][2]
            );

            // Use specialized conversion that includes coordinate system transformation
            Quaternion globalRotation = GlobalOrientationToQuaternion(globalAxisAngle);

            // Apply to pelvis
            if (jointMap.ContainsKey("pelvis") && jointMap["pelvis"] != null)
            {
                jointMap["pelvis"].localRotation = globalRotation;
            }
        }

        // Apply root translation (global position)
        if (applyTranslation && motionData.trans != null && frameIndex < motionData.trans.Length)
        {
            Vector3 translation = new Vector3(
                -(motionData.trans[frameIndex][0] - motionData.trans[0][0]), // Invert X for Unity coordinate system
                (motionData.trans[frameIndex][1] - motionData.trans[0][1]),
                (motionData.trans[frameIndex][2] - motionData.trans[0][2])
            );

            // Apply same coordinate system transformation to translation
            Quaternion coordinateCorrection = Quaternion.Euler(-90f, 180f, 0f);
            Vector3 transformedTranslation = coordinateCorrection * translation;

            jointMap["pelvis"].localPosition = initPelvisPosition + transformedTranslation;
        }

        // Apply body pose (21 joints, excluding root)
        ApplyBodyPose(frameIndex);

        // Apply hand poses if available and enabled
        if (animateHands)
        {
            ApplyHandPoses(frameIndex);
        }
    }

    void ApplyFrameInterpolated(int frame1, int frame2, float t)
    {
        if (frame1 < 0 || frame1 >= motionData.num_frames) return;
        if (frame2 < 0 || frame2 >= motionData.num_frames) return;

        // Interpolate global orientation (root rotation)
        if (applyRootRotation && motionData.global_orient != null &&
            frame1 < motionData.global_orient.Length && frame2 < motionData.global_orient.Length)
        {
            Vector3 globalAxisAngle1 = new Vector3(
                motionData.global_orient[frame1][0],
                motionData.global_orient[frame1][1],
                motionData.global_orient[frame1][2]
            );

            Vector3 globalAxisAngle2 = new Vector3(
                motionData.global_orient[frame2][0],
                motionData.global_orient[frame2][1],
                motionData.global_orient[frame2][2]
            );

            Quaternion globalRotation1 = GlobalOrientationToQuaternion(globalAxisAngle1);
            Quaternion globalRotation2 = GlobalOrientationToQuaternion(globalAxisAngle2);
            Quaternion interpolatedRotation = Quaternion.Slerp(globalRotation1, globalRotation2, t);

            // Apply to pelvis
            if (jointMap.ContainsKey("pelvis") && jointMap["pelvis"] != null)
            {
                jointMap["pelvis"].localRotation = interpolatedRotation;
            }
        }

        // Interpolate root translation (global position)
        if (applyTranslation && motionData.trans != null &&
            frame1 < motionData.trans.Length && frame2 < motionData.trans.Length)
        {
            Vector3 translation1 = new Vector3(
                -(motionData.trans[frame1][0] - motionData.trans[0][0]),
                (motionData.trans[frame1][1] - motionData.trans[0][1]),
                (motionData.trans[frame1][2] - motionData.trans[0][2])
            );

            Vector3 translation2 = new Vector3(
                -(motionData.trans[frame2][0] - motionData.trans[0][0]),
                (motionData.trans[frame2][1] - motionData.trans[0][1]),
                (motionData.trans[frame2][2] - motionData.trans[0][2])
            );

            Quaternion coordinateCorrection = Quaternion.Euler(-90f, 180f, 0f);
            Vector3 transformedTranslation1 = coordinateCorrection * translation1;
            Vector3 transformedTranslation2 = coordinateCorrection * translation2;
            Vector3 interpolatedTranslation = Vector3.Lerp(transformedTranslation1, transformedTranslation2, t);

            jointMap["pelvis"].localPosition = initPelvisPosition + interpolatedTranslation;
        }

        // Apply body pose with interpolation (21 joints, excluding root)
        ApplyBodyPoseInterpolated(frame1, frame2, t);

        // Apply hand poses with interpolation if available and enabled
        if (animateHands)
        {
            ApplyHandPosesInterpolated(frame1, frame2, t);
        }
    }

    void ApplyBodyPose(int frameIndex)
    {
        if (motionData.body_pose == null || frameIndex >= motionData.body_pose.Length)
            return;

        // Body pose has 63 values (21 joints x 3) for joints 1-21
        // Joint 0 (pelvis) rotation is handled by global_orient
        for (int i = 1; i < BODY_JOINT_NAMES.Length; i++)
        {
            string jointName = BODY_JOINT_NAMES[i];
            if (!jointMap.ContainsKey(jointName) || jointMap[jointName] == null)
                continue;

            // No swapping needed - array names are already swapped
            int poseIndex = (i - 1) * 3;
            if (poseIndex + 2 >= motionData.body_pose[frameIndex].Length)
                continue;

            Vector3 axisAngle = new Vector3(
                motionData.body_pose[frameIndex][poseIndex],
                motionData.body_pose[frameIndex][poseIndex + 1],
                motionData.body_pose[frameIndex][poseIndex + 2]
            );

            Quaternion rotation = AxisAngleToQuaternion(axisAngle);
            jointMap[jointName].localRotation = rotation;
        }
    }

    void ApplyBodyPoseInterpolated(int frame1, int frame2, float t)
    {
        if (motionData.body_pose == null || frame1 >= motionData.body_pose.Length || frame2 >= motionData.body_pose.Length)
            return;

        // Body pose has 63 values (21 joints x 3) for joints 1-21
        // Joint 0 (pelvis) rotation is handled by global_orient
        for (int i = 1; i < BODY_JOINT_NAMES.Length; i++)
        {
            string jointName = BODY_JOINT_NAMES[i];
            if (!jointMap.ContainsKey(jointName) || jointMap[jointName] == null)
                continue;

            int poseIndex = (i - 1) * 3;
            if (poseIndex + 2 >= motionData.body_pose[frame1].Length || poseIndex + 2 >= motionData.body_pose[frame2].Length)
                continue;

            Vector3 axisAngle1 = new Vector3(
                motionData.body_pose[frame1][poseIndex],
                motionData.body_pose[frame1][poseIndex + 1],
                motionData.body_pose[frame1][poseIndex + 2]
            );

            Vector3 axisAngle2 = new Vector3(
                motionData.body_pose[frame2][poseIndex],
                motionData.body_pose[frame2][poseIndex + 1],
                motionData.body_pose[frame2][poseIndex + 2]
            );

            Quaternion rotation1 = AxisAngleToQuaternion(axisAngle1);
            Quaternion rotation2 = AxisAngleToQuaternion(axisAngle2);
            Quaternion interpolatedRotation = Quaternion.Slerp(rotation1, rotation2, t);

            jointMap[jointName].localRotation = interpolatedRotation;
        }
    }

    void ApplyHandPoses(int frameIndex)
    {
        float[][] leftHandData = motionData.left_hand_pose;
        float[][] rightHandData = motionData.right_hand_pose;

        // Left hand - apply 45 parameters to 15 finger joints
        if (leftHandData != null && frameIndex < leftHandData.Length)
        {
            for (int i = 0; i < LEFT_HAND_JOINT_NAMES.Length && i < 15; i++)
            {
                string jointName = LEFT_HAND_JOINT_NAMES[i];
                if (!jointMap.ContainsKey(jointName) || jointMap[jointName] == null)
                    continue;

                int poseIndex = i * 3;
                if (poseIndex + 2 >= leftHandData[frameIndex].Length)
                    continue;

                Vector3 axisAngle = new Vector3(
                    leftHandData[frameIndex][poseIndex],
                    leftHandData[frameIndex][poseIndex + 1],
                    leftHandData[frameIndex][poseIndex + 2]
                );

                Quaternion rotation = AxisAngleToQuaternion(axisAngle);
                jointMap[jointName].localRotation = rotation;
            }
        }

        // Right hand - apply 45 parameters to 15 finger joints
        if (rightHandData != null && frameIndex < rightHandData.Length)
        {
            for (int i = 0; i < RIGHT_HAND_JOINT_NAMES.Length && i < 15; i++)
            {
                string jointName = RIGHT_HAND_JOINT_NAMES[i];
                if (!jointMap.ContainsKey(jointName) || jointMap[jointName] == null)
                    continue;

                int poseIndex = i * 3;
                if (poseIndex + 2 >= rightHandData[frameIndex].Length)
                    continue;

                Vector3 axisAngle = new Vector3(
                    rightHandData[frameIndex][poseIndex],
                    rightHandData[frameIndex][poseIndex + 1],
                    rightHandData[frameIndex][poseIndex + 2]
                );

                Quaternion rotation = AxisAngleToQuaternion(axisAngle);
                jointMap[jointName].localRotation = rotation;
            }
        }
    }

    void ApplyHandPosesInterpolated(int frame1, int frame2, float t)
    {
        float[][] leftHandData = motionData.left_hand_pose;
        float[][] rightHandData = motionData.right_hand_pose;

        // Left hand - interpolate 45 parameters for 15 finger joints
        if (leftHandData != null && frame1 < leftHandData.Length && frame2 < leftHandData.Length)
        {
            for (int i = 0; i < LEFT_HAND_JOINT_NAMES.Length && i < 15; i++)
            {
                string jointName = LEFT_HAND_JOINT_NAMES[i];
                if (!jointMap.ContainsKey(jointName) || jointMap[jointName] == null)
                    continue;

                int poseIndex = i * 3;
                if (poseIndex + 2 >= leftHandData[frame1].Length || poseIndex + 2 >= leftHandData[frame2].Length)
                    continue;

                Vector3 axisAngle1 = new Vector3(
                    leftHandData[frame1][poseIndex],
                    leftHandData[frame1][poseIndex + 1],
                    leftHandData[frame1][poseIndex + 2]
                );

                Vector3 axisAngle2 = new Vector3(
                    leftHandData[frame2][poseIndex],
                    leftHandData[frame2][poseIndex + 1],
                    leftHandData[frame2][poseIndex + 2]
                );

                Quaternion rotation1 = AxisAngleToQuaternion(axisAngle1);
                Quaternion rotation2 = AxisAngleToQuaternion(axisAngle2);
                Quaternion interpolatedRotation = Quaternion.Slerp(rotation1, rotation2, t);

                jointMap[jointName].localRotation = interpolatedRotation;
            }
        }

        // Right hand - interpolate 45 parameters for 15 finger joints
        if (rightHandData != null && frame1 < rightHandData.Length && frame2 < rightHandData.Length)
        {
            for (int i = 0; i < RIGHT_HAND_JOINT_NAMES.Length && i < 15; i++)
            {
                string jointName = RIGHT_HAND_JOINT_NAMES[i];
                if (!jointMap.ContainsKey(jointName) || jointMap[jointName] == null)
                    continue;

                int poseIndex = i * 3;
                if (poseIndex + 2 >= rightHandData[frame1].Length || poseIndex + 2 >= rightHandData[frame2].Length)
                    continue;

                Vector3 axisAngle1 = new Vector3(
                    rightHandData[frame1][poseIndex],
                    rightHandData[frame1][poseIndex + 1],
                    rightHandData[frame1][poseIndex + 2]
                );

                Vector3 axisAngle2 = new Vector3(
                    rightHandData[frame2][poseIndex],
                    rightHandData[frame2][poseIndex + 1],
                    rightHandData[frame2][poseIndex + 2]
                );

                Quaternion rotation1 = AxisAngleToQuaternion(axisAngle1);
                Quaternion rotation2 = AxisAngleToQuaternion(axisAngle2);
                Quaternion interpolatedRotation = Quaternion.Slerp(rotation1, rotation2, t);

                jointMap[jointName].localRotation = interpolatedRotation;
            }
        }
    }

    Quaternion AxisAngleToQuaternion(Vector3 axisAngle)
    {
        float angle = axisAngle.magnitude;

        if (angle < 0.0001f)
        {
            return Quaternion.identity;
        }

        Vector3 axis = axisAngle / angle;
        // Invert axis for Unity coordinate system
        axis.y = -axis.y;
        axis.z = -axis.z;
        return Quaternion.AngleAxis(angle * Mathf.Rad2Deg, axis);
    }

    // Converts AMASS global orientation axis-angle to Unity quaternion with proper coordinate system transformation
    // This incorporates the coordinate system conversion directly, eliminating need for root correction
    Quaternion GlobalOrientationToQuaternion(Vector3 axisAngle)
    {
        // First convert from AMASS axis-angle to quaternion with coordinate conversion
        Quaternion amassRotation = AxisAngleToQuaternion(axisAngle);

        // Apply coordinate system transformation: Euler(-90, 180, 0)
        // This aligns AMASS coordinate system with Unity's coordinate system
        Quaternion coordinateCorrection = Quaternion.Euler(-90f, 180f, 0f);

        // Combine: correction is applied in parent space, so we do correction * amassRotation
        return coordinateCorrection * amassRotation;
    }

    Transform FindDeepChild(Transform parent, string name)
    {
        // Try exact match first
        Transform result = parent.Find(name);
        if (result != null) return result;

        // Try case-insensitive search
        foreach (Transform child in parent)
        {
            if (child.name.ToLower() == name.ToLower())
                return child;

            result = FindDeepChild(child, name);
            if (result != null)
                return result;
        }

        return null;
    }

    void OnGUI()
    {
        if (!showDebugInfo || motionData == null) return;

        GUILayout.BeginArea(new Rect(10, 10, 380, 260));
        GUILayout.Box("AMASS Motion Player", GUILayout.Width(370));

        // Display timing information
        float currentTime = currentFrameTime / motionData.fps;
        float totalTime = GetCurrentDuration();
        float originalDuration = GetOriginalDuration();

        GUILayout.Label($"Frame: {currentFrameTime:F2} / {motionData.num_frames}");
        GUILayout.Label($"Time: {currentTime:F2}s / {totalTime:F2}s");

        // Show playback mode info
        if (playbackMode == PlaybackMode.SpeedMultiplier)
        {
            GUILayout.Label($"Mode: Speed Multiplier ({speedMultiplier:F2}x)");
            GUILayout.Label($"Original Duration: {originalDuration:F2}s");
        }
        else
        {
            float effectiveSpeed = GetEffectiveSpeed();
            GUILayout.Label($"Mode: Total Duration ({totalDuration:F2}s)");
            GUILayout.Label($"Speed: {effectiveSpeed:F2}x | Original: {originalDuration:F2}s");
        }

        GUILayout.Label($"Status: {(isPlaying ? "Playing" : "Paused")}");
        GUILayout.Label($"Interpolation: {(useInterpolation ? "ON" : "OFF")}");

        GUILayout.BeginHorizontal();
        if (GUILayout.Button(isPlaying ? "Pause" : "Play", GUILayout.Width(80)))
        {
            if (isPlaying) Pause();
            else Play();
        }

        if (GUILayout.Button("Stop", GUILayout.Width(80)))
        {
            Stop();
        }

        if (GUILayout.Button("Reset", GUILayout.Width(80)))
        {
            SetFrame(0);
        }
        GUILayout.EndHorizontal();

        // Frame slider
        GUILayout.Label("Scrub Frame:");
        float newFrameTime = GUILayout.HorizontalSlider(currentFrameTime, 0, motionData.num_frames - 1, GUILayout.Width(360));
        if (Mathf.Abs(newFrameTime - currentFrameTime) > 0.01f)
        {
            currentFrameTime = newFrameTime;
            currentFrame = Mathf.FloorToInt(currentFrameTime);
            if (useInterpolation)
            {
                int nextFrame = Mathf.Min(currentFrame + 1, motionData.num_frames - 1);
                float t = currentFrameTime - currentFrame;
                ApplyFrameInterpolated(currentFrame, nextFrame, t);
            }
            else
            {
                ApplyFrame(currentFrame);
            }
        }

        GUILayout.EndArea();
    }

    void OnDrawGizmos()
    {
        if (!showGizmos || jointMap == null || !Application.isPlaying) return;

        // Draw body joints
        Gizmos.color = Color.green;
        foreach (var kvp in jointMap)
        {
            if (kvp.Value != null)
            {
                Gizmos.DrawWireSphere(kvp.Value.position, 0.02f);
            }
        }

        // Draw root position
        //if (smplxRoot != null)
        //{
        //    Gizmos.color = Color.red;
        //    Gizmos.DrawWireSphere(smplxRoot.position, 0.05f);
        //}
    }
}

// Simple JSON parser for nested arrays
public static class MiniJSON
{
    public static class Json
    {
        public static object Deserialize(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            return Parser.Parse(json);
        }
    }

    sealed class Parser
    {
        const string WHITE_SPACE = " \t\n\r";
        const string WORD_BREAK = " \t\n\r{}[],:\"";

        enum TOKEN
        {
            NONE,
            CURLY_OPEN,
            CURLY_CLOSE,
            SQUARED_OPEN,
            SQUARED_CLOSE,
            COLON,
            COMMA,
            STRING,
            NUMBER,
            TRUE,
            FALSE,
            NULL
        }

        StringReader json;

        Parser(string jsonString)
        {
            json = new StringReader(jsonString);
        }

        public static object Parse(string jsonString)
        {
            var instance = new Parser(jsonString);
            return instance.ParseValue();
        }

        Dictionary<string, object> ParseObject()
        {
            Dictionary<string, object> table = new Dictionary<string, object>();
            json.Read();

            while (true)
            {
                switch (NextToken)
                {
                    case TOKEN.NONE:
                        return null;
                    case TOKEN.COMMA:
                        continue;
                    case TOKEN.CURLY_CLOSE:
                        return table;
                    default:
                        string name = ParseString();
                        if (name == null) return null;
                        if (NextToken != TOKEN.COLON) return null;
                        json.Read();
                        table[name] = ParseValue();
                        break;
                }
            }
        }

        List<object> ParseArray()
        {
            List<object> array = new List<object>();
            json.Read();

            var parsing = true;
            while (parsing)
            {
                TOKEN nextToken = NextToken;

                switch (nextToken)
                {
                    case TOKEN.NONE:
                        return null;
                    case TOKEN.COMMA:
                        continue;
                    case TOKEN.SQUARED_CLOSE:
                        parsing = false;
                        break;
                    default:
                        object value = ParseByToken(nextToken);
                        array.Add(value);
                        break;
                }
            }

            return array;
        }

        object ParseValue()
        {
            TOKEN nextToken = NextToken;
            return ParseByToken(nextToken);
        }

        object ParseByToken(TOKEN token)
        {
            switch (token)
            {
                case TOKEN.STRING:
                    return ParseString();
                case TOKEN.NUMBER:
                    return ParseNumber();
                case TOKEN.CURLY_OPEN:
                    return ParseObject();
                case TOKEN.SQUARED_OPEN:
                    return ParseArray();
                case TOKEN.TRUE:
                    return true;
                case TOKEN.FALSE:
                    return false;
                case TOKEN.NULL:
                    return null;
                default:
                    return null;
            }
        }

        string ParseString()
        {
            System.Text.StringBuilder s = new System.Text.StringBuilder();
            char c;

            json.Read();

            bool parsing = true;
            while (parsing)
            {
                if (json.Peek() == -1) break;

                c = NextChar;
                switch (c)
                {
                    case '"':
                        parsing = false;
                        break;
                    case '\\':
                        if (json.Peek() == -1)
                        {
                            parsing = false;
                            break;
                        }

                        c = NextChar;
                        switch (c)
                        {
                            case '"':
                            case '\\':
                            case '/':
                                s.Append(c);
                                break;
                            case 'b':
                                s.Append('\b');
                                break;
                            case 'f':
                                s.Append('\f');
                                break;
                            case 'n':
                                s.Append('\n');
                                break;
                            case 'r':
                                s.Append('\r');
                                break;
                            case 't':
                                s.Append('\t');
                                break;
                        }
                        break;
                    default:
                        s.Append(c);
                        break;
                }
            }

            return s.ToString();
        }

        object ParseNumber()
        {
            string number = NextWord;

            if (number.IndexOf('.') == -1)
            {
                long parsedInt;
                long.TryParse(number, out parsedInt);
                return parsedInt;
            }

            double parsedDouble;
            double.TryParse(number, out parsedDouble);
            return parsedDouble;
        }

        void EatWhitespace()
        {
            while (WHITE_SPACE.IndexOf(PeekChar) != -1)
            {
                json.Read();

                if (json.Peek() == -1) break;
            }
        }

        char PeekChar
        {
            get { return System.Convert.ToChar(json.Peek()); }
        }

        char NextChar
        {
            get { return System.Convert.ToChar(json.Read()); }
        }

        string NextWord
        {
            get
            {
                System.Text.StringBuilder word = new System.Text.StringBuilder();

                while (WORD_BREAK.IndexOf(PeekChar) == -1)
                {
                    word.Append(NextChar);

                    if (json.Peek() == -1) break;
                }

                return word.ToString();
            }
        }

        TOKEN NextToken
        {
            get
            {
                EatWhitespace();

                if (json.Peek() == -1) return TOKEN.NONE;

                switch (PeekChar)
                {
                    case '{':
                        return TOKEN.CURLY_OPEN;
                    case '}':
                        json.Read();
                        return TOKEN.CURLY_CLOSE;
                    case '[':
                        return TOKEN.SQUARED_OPEN;
                    case ']':
                        json.Read();
                        return TOKEN.SQUARED_CLOSE;
                    case ',':
                        json.Read();
                        return TOKEN.COMMA;
                    case '"':
                        return TOKEN.STRING;
                    case ':':
                        return TOKEN.COLON;
                    case '0':
                    case '1':
                    case '2':
                    case '3':
                    case '4':
                    case '5':
                    case '6':
                    case '7':
                    case '8':
                    case '9':
                    case '-':
                        return TOKEN.NUMBER;
                }

                switch (NextWord)
                {
                    case "false":
                        return TOKEN.FALSE;
                    case "true":
                        return TOKEN.TRUE;
                    case "null":
                        return TOKEN.NULL;
                }

                return TOKEN.NONE;
            }
        }
    }
}