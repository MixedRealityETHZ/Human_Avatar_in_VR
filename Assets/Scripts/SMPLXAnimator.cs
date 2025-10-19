//using UnityEngine;
//using System.Collections.Generic;
//using System.IO;
//using System.Linq;

//public class AMASSMotionPlayer : MonoBehaviour
//{
//    [Header("SMPL-X Model")]
//    [Tooltip("Root transform of your SMPL-X model")]
//    public Transform smplxRoot;

//    [Header("Motion Data")]
//    [Tooltip("JSON file converted from AMASS .npz")]
//    public TextAsset motionJsonFile;

//    [Header("Playback Settings")]
//    public bool playOnStart = true;
//    public bool loop = true;
//    [Range(0.1f, 3f)]
//    public float speedMultiplier = 1.0f;

//    [Header("Animation Options")]
//    [Tooltip("Animate hand poses (if available in data)")]
//    public bool animateHands = true;
//    [Tooltip("Apply root translation (body movement in space)")]
//    public bool applyTranslation = true;
//    [Tooltip("Apply root rotation")]
//    public bool applyRootRotation = true;

//    [Header("Coordinate System")]
//    [Tooltip("Convert translation from AMASS (Z-up) to Unity (Y-up)")]
//    public bool convertTranslation = false;
//    [Tooltip("Convert rotations from AMASS (Z-up) to Unity (Y-up)")]
//    public bool convertRotations = false;
//    [Tooltip("Swap left and right joints (fixes left/right limb swap)")]
//    public bool swapLeftRight = true;
//    [Tooltip("Negate specific translation axes (use -1 to flip, 1 to keep)")]
//    public Vector3 translationScale = new Vector3(1, 1, 1);

//    [Header("Rotation Fix")]
//    [Tooltip("Invert arm rotations to fix backward bending")]
//    public bool invertArmRotations = false;
//    [Tooltip("Apply 180-degree rotation correction to root")]
//    public bool flipRootOrientation = false;
//    [Tooltip("Which axis to flip around (X, Y, or Z)")]
//    public Vector3 flipAxis = new Vector3(1, 0, 0);

//    [Header("Debug")]
//    public bool showDebugInfo = false;
//    public bool showGizmos = false;

//    private MotionDataParsed motionData;
//    private Dictionary<string, Transform> jointMap;
//    private int currentFrame = 0;
//    private float frameTimer = 0f;
//    private float frameDuration;
//    private bool isPlaying = false;

//    // SMPL-X body joint hierarchy (22 body joints - same as SMPL+H)
//    private readonly string[] BODY_JOINT_NAMES = new string[]
//    {
//        "pelvis",           // 0 - Root
//        "left_hip",         // 1
//        "right_hip",        // 2
//        "spine1",           // 3
//        "left_knee",        // 4
//        "right_knee",       // 5
//        "spine2",           // 6
//        "left_ankle",       // 7
//        "right_ankle",      // 8
//        "spine3",           // 9
//        "left_foot",        // 10
//        "right_foot",       // 11
//        "neck",             // 12
//        "left_collar",      // 13
//        "right_collar",     // 14
//        "head",             // 15
//        "left_shoulder",    // 16
//        "right_shoulder",   // 17
//        "left_elbow",       // 18
//        "right_elbow",      // 19
//        "left_wrist",       // 20
//        "right_wrist"       // 21
//    };

//    // SMPL-X hand joint names (15 joints per hand)
//    private readonly string[] LEFT_HAND_JOINT_NAMES = new string[]
//    {
//        "left_index1", "left_index2", "left_index3",
//        "left_middle1", "left_middle2", "left_middle3",
//        "left_pinky1", "left_pinky2", "left_pinky3",
//        "left_ring1", "left_ring2", "left_ring3",
//        "left_thumb1", "left_thumb2", "left_thumb3"
//    };

//    private readonly string[] RIGHT_HAND_JOINT_NAMES = new string[]
//    {
//        "right_index1", "right_index2", "right_index3",
//        "right_middle1", "right_middle2", "right_middle3",
//        "right_pinky1", "right_pinky2", "right_pinky3",
//        "right_ring1", "right_ring2", "right_ring3",
//        "right_thumb1", "right_thumb2", "right_thumb3"
//    };

//    // Helper class for parsing the JSON properly
//    [System.Serializable]
//    public class MotionDataParsed
//    {
//        public float fps;
//        public int num_frames;
//        public float[][] global_orient;
//        public float[][] body_pose;
//        public float[][] trans;
//        public float[][] left_hand_pose;
//        public float[][] right_hand_pose;
//        public string gender;
//    }

//    void Start()
//    {
//        if (smplxRoot == null)
//        {
//            Debug.LogError("SMPL-X root not assigned!");
//            return;
//        }

//        if (motionJsonFile != null)
//        {
//            LoadMotionData(motionJsonFile.text);

//            if (playOnStart && motionData != null)
//            {
//                Play();
//            }
//        }
//        else
//        {
//            Debug.LogWarning("No motion JSON file assigned!");
//        }
//    }

//    public void LoadMotionData(string jsonContent)
//    {
//        try
//        {
//            // Parse JSON manually since Unity's JsonUtility doesn't handle nested arrays well
//            motionData = ParseMotionJson(jsonContent);

//            if (motionData == null)
//            {
//                Debug.LogError("Failed to parse motion JSON!");
//                return;
//            }

//            frameDuration = 1.0f / motionData.fps;

//            // Build joint mapping
//            BuildJointMap();

//            // Verify we found the necessary joints
//            int foundBodyJoints = 0;
//            foreach (var joint in BODY_JOINT_NAMES)
//            {
//                if (jointMap.ContainsKey(joint) && jointMap[joint] != null)
//                    foundBodyJoints++;
//            }

//            Debug.Log($"=== AMASS Motion Loaded ===");
//            Debug.Log($"Frames: {motionData.num_frames}");
//            Debug.Log($"FPS: {motionData.fps}");
//            Debug.Log($"Duration: {motionData.num_frames / motionData.fps:F2}s");
//            Debug.Log($"Gender: {motionData.gender}");
//            Debug.Log($"Body joints found: {foundBodyJoints}/{BODY_JOINT_NAMES.Length}");
//            Debug.Log($"Has hand data: {motionData.left_hand_pose != null && motionData.left_hand_pose.Length > 0}");

//            if (foundBodyJoints < BODY_JOINT_NAMES.Length)
//            {
//                Debug.LogWarning($"Only found {foundBodyJoints}/{BODY_JOINT_NAMES.Length} body joints. Check your SMPL-X rig joint names!");
//            }
//        }
//        catch (System.Exception e)
//        {
//            Debug.LogError($"Failed to load motion data: {e.Message}\n{e.StackTrace}");
//        }
//    }

//    // Manual JSON parsing to handle nested arrays properly
//    private MotionDataParsed ParseMotionJson(string json)
//    {
//        var data = new MotionDataParsed();

//        // Use MiniJSON or SimpleJSON if available, or parse manually
//        // For now, using a simple string-based parser
//        var dict = MiniJSON.Json.Deserialize(json) as Dictionary<string, object>;

//        if (dict == null)
//        {
//            Debug.LogError("Failed to parse JSON");
//            return null;
//        }

//        data.fps = System.Convert.ToSingle(dict["fps"]);
//        data.num_frames = System.Convert.ToInt32(dict["num_frames"]);
//        data.gender = dict["gender"] as string;

//        data.global_orient = ParseFloatArray2D(dict["global_orient"] as List<object>);
//        data.body_pose = ParseFloatArray2D(dict["body_pose"] as List<object>);
//        data.trans = ParseFloatArray2D(dict["trans"] as List<object>);

//        if (dict.ContainsKey("left_hand_pose") && dict["left_hand_pose"] != null)
//            data.left_hand_pose = ParseFloatArray2D(dict["left_hand_pose"] as List<object>);

//        if (dict.ContainsKey("right_hand_pose") && dict["right_hand_pose"] != null)
//            data.right_hand_pose = ParseFloatArray2D(dict["right_hand_pose"] as List<object>);

//        return data;
//    }

//    private float[][] ParseFloatArray2D(List<object> list)
//    {
//        if (list == null) return null;

//        float[][] result = new float[list.Count][];
//        for (int i = 0; i < list.Count; i++)
//        {
//            var innerList = list[i] as List<object>;
//            if (innerList != null)
//            {
//                result[i] = new float[innerList.Count];
//                for (int j = 0; j < innerList.Count; j++)
//                {
//                    result[i][j] = System.Convert.ToSingle(innerList[j]);
//                }
//            }
//        }
//        return result;
//    }

//    void BuildJointMap()
//    {
//        jointMap = new Dictionary<string, Transform>();

//        // Map body joints
//        foreach (string jointName in BODY_JOINT_NAMES)
//        {
//            Transform joint = FindDeepChild(smplxRoot, jointName);
//            if (joint != null)
//            {
//                jointMap[jointName] = joint;
//            }
//            else
//            {
//                Debug.LogWarning($"Body joint not found: {jointName}");
//            }
//        }

//        // Map hand joints if we're animating hands
//        if (animateHands)
//        {
//            foreach (string jointName in LEFT_HAND_JOINT_NAMES)
//            {
//                Transform joint = FindDeepChild(smplxRoot, jointName);
//                if (joint != null)
//                    jointMap[jointName] = joint;
//            }

//            foreach (string jointName in RIGHT_HAND_JOINT_NAMES)
//            {
//                Transform joint = FindDeepChild(smplxRoot, jointName);
//                if (joint != null)
//                    jointMap[jointName] = joint;
//            }
//        }
//    }

//    // Get the data index for a joint, with optional left/right swap
//    int GetJointDataIndex(int jointIndex)
//    {
//        if (!swapLeftRight) return jointIndex;

//        // Swap left/right pairs (based on BODY_JOINT_NAMES array indices)
//        switch (jointIndex)
//        {
//            // Hips
//            case 1: return 2;  // left_hip -> right_hip data
//            case 2: return 1;  // right_hip -> left_hip data

//            // Knees
//            case 4: return 5;  // left_knee -> right_knee data
//            case 5: return 4;  // right_knee -> left_knee data

//            // Ankles
//            case 7: return 8;  // left_ankle -> right_ankle data
//            case 8: return 7;  // right_ankle -> left_ankle data

//            // Feet
//            case 10: return 11; // left_foot -> right_foot data
//            case 11: return 10; // right_foot -> left_foot data

//            // Collars
//            case 13: return 14; // left_collar -> right_collar data
//            case 14: return 13; // right_collar -> left_collar data

//            // Shoulders
//            case 16: return 17; // left_shoulder -> right_shoulder data
//            case 17: return 16; // right_shoulder -> left_shoulder data

//            // Elbows
//            case 18: return 19; // left_elbow -> right_elbow data
//            case 19: return 18; // right_elbow -> left_elbow data

//            // Wrists
//            case 20: return 21; // left_wrist -> right_wrist data
//            case 21: return 20; // right_wrist -> left_wrist data

//            // Non-paired joints (pelvis, spine, neck, head)
//            default: return jointIndex;
//        }
//    }

//    // Check if a joint needs rotation inversion (for arms)
//    bool NeedsRotationInversion(string jointName)
//    {
//        if (!invertArmRotations) return false;

//        // Invert rotation for upper body arm chain
//        return jointName.Contains("shoulder") ||
//               jointName.Contains("elbow") ||
//               jointName.Contains("wrist") ||
//               jointName.Contains("collar");
//    }

//    public void Play()
//    {
//        if (motionData == null)
//        {
//            Debug.LogError("No motion data loaded!");
//            return;
//        }

//        isPlaying = true;
//        currentFrame = 0;
//        frameTimer = 0f;
//    }

//    public void Pause()
//    {
//        isPlaying = false;
//    }

//    public void Stop()
//    {
//        isPlaying = false;
//        currentFrame = 0;
//        frameTimer = 0f;
//    }

//    public void SetFrame(int frame)
//    {
//        if (motionData == null) return;
//        currentFrame = Mathf.Clamp(frame, 0, motionData.num_frames - 1);
//        ApplyFrame(currentFrame);
//    }

//    void Update()
//    {
//        if (!isPlaying || motionData == null) return;

//        frameTimer += Time.deltaTime * speedMultiplier;

//        if (frameTimer >= frameDuration)
//        {
//            frameTimer -= frameDuration;
//            currentFrame++;

//            if (currentFrame >= motionData.num_frames)
//            {
//                if (loop)
//                {
//                    currentFrame = 0;
//                }
//                else
//                {
//                    Stop();
//                    return;
//                }
//            }

//            ApplyFrame(currentFrame);
//        }
//    }

//    void ApplyFrame(int frameIndex)
//    {
//        if (frameIndex < 0 || frameIndex >= motionData.num_frames) return;

//        // Apply root translation (global position)
//        if (applyTranslation && motionData.trans != null && frameIndex < motionData.trans.Length)
//        {
//            Vector3 translation = new Vector3(
//                motionData.trans[frameIndex][0],
//                motionData.trans[frameIndex][1],
//                motionData.trans[frameIndex][2]
//            );

//            // Convert from AMASS coordinate system (Z-up) to Unity (Y-up)
//            if (convertTranslation)
//            {
//                // Apply AMASS to Unity coordinate transformation
//                // AMASS: Z-up, Unity: Y-up
//                // Transform: [[1, 0, 0], [0, 0, 1], [0, -1, 0]]
//                translation = new Vector3(translation.x, translation.z, -translation.y);
//            }

//            // Apply translation scale (for flipping axes)
//            translation = Vector3.Scale(translation, translationScale);

//            smplxRoot.localPosition = translation;
//        }

//        // Apply global orientation (root rotation)
//        if (applyRootRotation && motionData.global_orient != null && frameIndex < motionData.global_orient.Length)
//        {
//            Vector3 globalAxisAngle = new Vector3(
//                motionData.global_orient[frameIndex][0],
//                motionData.global_orient[frameIndex][1],
//                motionData.global_orient[frameIndex][2]
//            );

//            Quaternion globalRotation = AxisAngleToQuaternion(globalAxisAngle, convertRotations);

//            // Apply 180-degree flip correction if needed
//            if (flipRootOrientation)
//            {
//                Quaternion flipCorrection = Quaternion.AngleAxis(180f, flipAxis);
//                globalRotation = flipCorrection * globalRotation;
//            }

//            // Apply to pelvis, not root container
//            if (jointMap.ContainsKey("pelvis") && jointMap["pelvis"] != null)
//            {
//                jointMap["pelvis"].localRotation = globalRotation;
//            }
//        }

//        // Apply body pose (21 joints, excluding root)
//        ApplyBodyPose(frameIndex);

//        // Apply hand poses if available and enabled
//        if (animateHands)
//        {
//            ApplyHandPoses(frameIndex);
//        }
//    }

//    void ApplyBodyPose(int frameIndex)
//    {
//        if (motionData.body_pose == null || frameIndex >= motionData.body_pose.Length)
//            return;

//        // Body pose has 63 values (21 joints ¡Á 3) for joints 1-21
//        // Joint 0 (pelvis) rotation is handled by global_orient
//        for (int i = 1; i < BODY_JOINT_NAMES.Length; i++)
//        {
//            string jointName = BODY_JOINT_NAMES[i];
//            if (!jointMap.ContainsKey(jointName) || jointMap[jointName] == null)
//                continue;

//            // Get the data index (potentially swapped for left/right)
//            int dataIndex = GetJointDataIndex(i);

//            // body_pose array starts at index 0 for joint 1 (left_hip)
//            int poseIndex = (dataIndex - 1) * 3;
//            if (poseIndex + 2 >= motionData.body_pose[frameIndex].Length)
//                continue;

//            Vector3 axisAngle = new Vector3(
//                motionData.body_pose[frameIndex][poseIndex],
//                motionData.body_pose[frameIndex][poseIndex + 1],
//                motionData.body_pose[frameIndex][poseIndex + 2]
//            );

//            Quaternion rotation = AxisAngleToQuaternion(axisAngle, convertRotations);

//            // Apply rotation inversion for arm joints if needed
//            if (NeedsRotationInversion(jointName))
//            {
//                rotation = Quaternion.Inverse(rotation);
//            }

//            jointMap[jointName].localRotation = rotation;
//        }
//    }

//    void ApplyHandPoses(int frameIndex)
//    {
//        // Swap hand data if needed
//        float[][] leftHandData = swapLeftRight ? motionData.right_hand_pose : motionData.left_hand_pose;
//        float[][] rightHandData = swapLeftRight ? motionData.left_hand_pose : motionData.right_hand_pose;

//        // Left hand
//        if (leftHandData != null && frameIndex < leftHandData.Length)
//        {
//            for (int i = 0; i < LEFT_HAND_JOINT_NAMES.Length; i++)
//            {
//                string jointName = LEFT_HAND_JOINT_NAMES[i];
//                if (!jointMap.ContainsKey(jointName) || jointMap[jointName] == null)
//                    continue;

//                int poseIndex = i * 3;
//                if (poseIndex + 2 >= leftHandData[frameIndex].Length)
//                    continue;

//                Vector3 axisAngle = new Vector3(
//                    leftHandData[frameIndex][poseIndex],
//                    leftHandData[frameIndex][poseIndex + 1],
//                    leftHandData[frameIndex][poseIndex + 2]
//                );

//                Quaternion rotation = AxisAngleToQuaternion(axisAngle, convertRotations);

//                // Hand joints might also need inversion
//                if (invertArmRotations)
//                {
//                    rotation = Quaternion.Inverse(rotation);
//                }

//                jointMap[jointName].localRotation = rotation;
//            }
//        }

//        // Right hand
//        if (rightHandData != null && frameIndex < rightHandData.Length)
//        {
//            for (int i = 0; i < RIGHT_HAND_JOINT_NAMES.Length; i++)
//            {
//                string jointName = RIGHT_HAND_JOINT_NAMES[i];
//                if (!jointMap.ContainsKey(jointName) || jointMap[jointName] == null)
//                    continue;

//                int poseIndex = i * 3;
//                if (poseIndex + 2 >= rightHandData[frameIndex].Length)
//                    continue;

//                Vector3 axisAngle = new Vector3(
//                    rightHandData[frameIndex][poseIndex],
//                    rightHandData[frameIndex][poseIndex + 1],
//                    rightHandData[frameIndex][poseIndex + 2]
//                );

//                Quaternion rotation = AxisAngleToQuaternion(axisAngle, convertRotations);

//                // Hand joints might also need inversion
//                if (invertArmRotations)
//                {
//                    rotation = Quaternion.Inverse(rotation);
//                }

//                jointMap[jointName].localRotation = rotation;
//            }
//        }
//    }

//    Quaternion AxisAngleToQuaternion(Vector3 axisAngle, bool convertCoords = false)
//    {
//        float angle = axisAngle.magnitude;

//        if (angle < 0.0001f)
//        {
//            return Quaternion.identity;
//        }

//        Vector3 axis = axisAngle / angle;

//        // Convert coordinate system if needed
//        if (convertCoords)
//        {
//            // Convert from Z-up to Y-up coordinate system
//            axis = new Vector3(axis.x, axis.z, -axis.y);
//        }

//        return Quaternion.AngleAxis(angle * Mathf.Rad2Deg, axis);
//    }

//    Transform FindDeepChild(Transform parent, string name)
//    {
//        // Try exact match first
//        Transform result = parent.Find(name);
//        if (result != null) return result;

//        // Try case-insensitive search
//        foreach (Transform child in parent)
//        {
//            if (child.name.ToLower() == name.ToLower())
//                return child;

//            result = FindDeepChild(child, name);
//            if (result != null)
//                return result;
//        }

//        return null;
//    }

//    void OnGUI()
//    {
//        if (!showDebugInfo || motionData == null) return;

//        GUILayout.BeginArea(new Rect(10, 10, 350, 200));
//        GUILayout.Box("AMASS Motion Player", GUILayout.Width(340));

//        GUILayout.Label($"Frame: {currentFrame + 1} / {motionData.num_frames}");
//        GUILayout.Label($"Time: {(currentFrame / motionData.fps):F2}s / {(motionData.num_frames / motionData.fps):F2}s");
//        GUILayout.Label($"FPS: {motionData.fps} | Speed: {speedMultiplier}x");
//        GUILayout.Label($"Status: {(isPlaying ? "Playing" : "Paused")}");

//        GUILayout.BeginHorizontal();
//        if (GUILayout.Button(isPlaying ? "Pause" : "Play", GUILayout.Width(80)))
//        {
//            if (isPlaying) Pause();
//            else Play();
//        }

//        if (GUILayout.Button("Stop", GUILayout.Width(80)))
//        {
//            Stop();
//        }

//        if (GUILayout.Button("Reset", GUILayout.Width(80)))
//        {
//            SetFrame(0);
//        }
//        GUILayout.EndHorizontal();

//        // Frame slider
//        GUILayout.Label("Scrub Frame:");
//        float newFrame = GUILayout.HorizontalSlider(currentFrame, 0, motionData.num_frames - 1, GUILayout.Width(330));
//        if ((int)newFrame != currentFrame)
//        {
//            SetFrame((int)newFrame);
//        }

//        GUILayout.EndArea();
//    }

//    void OnDrawGizmos()
//    {
//        if (!showGizmos || jointMap == null || !Application.isPlaying) return;

//        // Draw body joints
//        Gizmos.color = Color.green;
//        foreach (var kvp in jointMap)
//        {
//            if (kvp.Value != null)
//            {
//                Gizmos.DrawWireSphere(kvp.Value.position, 0.02f);
//            }
//        }

//        // Draw root position
//        if (smplxRoot != null)
//        {
//            Gizmos.color = Color.red;
//            Gizmos.DrawWireSphere(smplxRoot.position, 0.05f);
//        }
//    }
//}

//// Simple JSON parser for nested arrays
//public static class MiniJSON
//{
//    public static class Json
//    {
//        public static object Deserialize(string json)
//        {
//            if (string.IsNullOrEmpty(json)) return null;
//            return Parser.Parse(json);
//        }
//    }

//    sealed class Parser
//    {
//        const string WHITE_SPACE = " \t\n\r";
//        const string WORD_BREAK = " \t\n\r{}[],:\"";

//        enum TOKEN
//        {
//            NONE,
//            CURLY_OPEN,
//            CURLY_CLOSE,
//            SQUARED_OPEN,
//            SQUARED_CLOSE,
//            COLON,
//            COMMA,
//            STRING,
//            NUMBER,
//            TRUE,
//            FALSE,
//            NULL
//        }

//        StringReader json;

//        Parser(string jsonString)
//        {
//            json = new StringReader(jsonString);
//        }

//        public static object Parse(string jsonString)
//        {
//            var instance = new Parser(jsonString);
//            return instance.ParseValue();
//        }

//        Dictionary<string, object> ParseObject()
//        {
//            Dictionary<string, object> table = new Dictionary<string, object>();
//            json.Read();

//            while (true)
//            {
//                switch (NextToken)
//                {
//                    case TOKEN.NONE:
//                        return null;
//                    case TOKEN.COMMA:
//                        continue;
//                    case TOKEN.CURLY_CLOSE:
//                        return table;
//                    default:
//                        string name = ParseString();
//                        if (name == null) return null;
//                        if (NextToken != TOKEN.COLON) return null;
//                        json.Read();
//                        table[name] = ParseValue();
//                        break;
//                }
//            }
//        }

//        List<object> ParseArray()
//        {
//            List<object> array = new List<object>();
//            json.Read();

//            var parsing = true;
//            while (parsing)
//            {
//                TOKEN nextToken = NextToken;

//                switch (nextToken)
//                {
//                    case TOKEN.NONE:
//                        return null;
//                    case TOKEN.COMMA:
//                        continue;
//                    case TOKEN.SQUARED_CLOSE:
//                        parsing = false;
//                        break;
//                    default:
//                        object value = ParseByToken(nextToken);
//                        array.Add(value);
//                        break;
//                }
//            }

//            return array;
//        }

//        object ParseValue()
//        {
//            TOKEN nextToken = NextToken;
//            return ParseByToken(nextToken);
//        }

//        object ParseByToken(TOKEN token)
//        {
//            switch (token)
//            {
//                case TOKEN.STRING:
//                    return ParseString();
//                case TOKEN.NUMBER:
//                    return ParseNumber();
//                case TOKEN.CURLY_OPEN:
//                    return ParseObject();
//                case TOKEN.SQUARED_OPEN:
//                    return ParseArray();
//                case TOKEN.TRUE:
//                    return true;
//                case TOKEN.FALSE:
//                    return false;
//                case TOKEN.NULL:
//                    return null;
//                default:
//                    return null;
//            }
//        }

//        string ParseString()
//        {
//            System.Text.StringBuilder s = new System.Text.StringBuilder();
//            char c;

//            json.Read();

//            bool parsing = true;
//            while (parsing)
//            {
//                if (json.Peek() == -1) break;

//                c = NextChar;
//                switch (c)
//                {
//                    case '"':
//                        parsing = false;
//                        break;
//                    case '\\':
//                        if (json.Peek() == -1)
//                        {
//                            parsing = false;
//                            break;
//                        }

//                        c = NextChar;
//                        switch (c)
//                        {
//                            case '"':
//                            case '\\':
//                            case '/':
//                                s.Append(c);
//                                break;
//                            case 'b':
//                                s.Append('\b');
//                                break;
//                            case 'f':
//                                s.Append('\f');
//                                break;
//                            case 'n':
//                                s.Append('\n');
//                                break;
//                            case 'r':
//                                s.Append('\r');
//                                break;
//                            case 't':
//                                s.Append('\t');
//                                break;
//                        }
//                        break;
//                    default:
//                        s.Append(c);
//                        break;
//                }
//            }

//            return s.ToString();
//        }

//        object ParseNumber()
//        {
//            string number = NextWord;

//            if (number.IndexOf('.') == -1)
//            {
//                long parsedInt;
//                long.TryParse(number, out parsedInt);
//                return parsedInt;
//            }

//            double parsedDouble;
//            double.TryParse(number, out parsedDouble);
//            return parsedDouble;
//        }

//        void EatWhitespace()
//        {
//            while (WHITE_SPACE.IndexOf(PeekChar) != -1)
//            {
//                json.Read();

//                if (json.Peek() == -1) break;
//            }
//        }

//        char PeekChar
//        {
//            get { return System.Convert.ToChar(json.Peek()); }
//        }

//        char NextChar
//        {
//            get { return System.Convert.ToChar(json.Read()); }
//        }

//        string NextWord
//        {
//            get
//            {
//                System.Text.StringBuilder word = new System.Text.StringBuilder();

//                while (WORD_BREAK.IndexOf(PeekChar) == -1)
//                {
//                    word.Append(NextChar);

//                    if (json.Peek() == -1) break;
//                }

//                return word.ToString();
//            }
//        }

//        TOKEN NextToken
//        {
//            get
//            {
//                EatWhitespace();

//                if (json.Peek() == -1) return TOKEN.NONE;

//                switch (PeekChar)
//                {
//                    case '{':
//                        return TOKEN.CURLY_OPEN;
//                    case '}':
//                        json.Read();
//                        return TOKEN.CURLY_CLOSE;
//                    case '[':
//                        return TOKEN.SQUARED_OPEN;
//                    case ']':
//                        json.Read();
//                        return TOKEN.SQUARED_CLOSE;
//                    case ',':
//                        json.Read();
//                        return TOKEN.COMMA;
//                    case '"':
//                        return TOKEN.STRING;
//                    case ':':
//                        return TOKEN.COLON;
//                    case '0':
//                    case '1':
//                    case '2':
//                    case '3':
//                    case '4':
//                    case '5':
//                    case '6':
//                    case '7':
//                    case '8':
//                    case '9':
//                    case '-':
//                        return TOKEN.NUMBER;
//                }

//                switch (NextWord)
//                {
//                    case "false":
//                        return TOKEN.FALSE;
//                    case "true":
//                        return TOKEN.TRUE;
//                    case "null":
//                        return TOKEN.NULL;
//                }

//                return TOKEN.NONE;
//            }
//        }
//    }
//}


using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public class AMASSMotionPlayer : MonoBehaviour
{
    [Header("SMPL-X Model")]
    [Tooltip("Root transform of your SMPL-X model")]
    public Transform smplxRoot;

    [Header("Motion Data")]
    [Tooltip("JSON file converted from AMASS .npz")]
    public TextAsset motionJsonFile;

    [Header("Playback Settings")]
    public bool playOnStart = true;
    public bool loop = true;
    [Range(0.1f, 3f)]
    public float speedMultiplier = 1.0f;

    [Header("Animation Options")]
    [Tooltip("Animate hand poses (if available in data)")]
    public bool animateHands = true;
    [Tooltip("Apply root translation (body movement in space)")]
    public bool applyTranslation = true;
    [Tooltip("Apply root rotation")]
    public bool applyRootRotation = true;

    [Header("Debug")]
    public bool showDebugInfo = false;
    public bool showGizmos = false;

    private MotionDataParsed motionData;
    private Dictionary<string, Transform> jointMap;
    private int currentFrame = 0;
    private float frameTimer = 0f;
    private float frameDuration;
    private bool isPlaying = false;

    // SMPL-X body joint hierarchy (22 body joints - same as SMPL+H)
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

    // SMPL-X hand joint names (15 joints per hand)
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
            Debug.Log($"Duration: {motionData.num_frames / motionData.fps:F2}s");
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

    // Swap left/right joint data indices (built-in for Unity SMPL-X compatibility)
    int GetSwappedJointIndex(int jointIndex)
    {
        // Swap left/right pairs (based on BODY_JOINT_NAMES array indices)
        switch (jointIndex)
        {
            // Hips
            case 1: return 2;  // left_hip -> right_hip data
            case 2: return 1;  // right_hip -> left_hip data

            // Knees
            case 4: return 5;  // left_knee -> right_knee data
            case 5: return 4;  // right_knee -> left_knee data

            // Ankles
            case 7: return 8;  // left_ankle -> right_ankle data
            case 8: return 7;  // right_ankle -> left_ankle data

            // Feet
            case 10: return 11; // left_foot -> right_foot data
            case 11: return 10; // right_foot -> left_foot data

            // Collars
            case 13: return 14; // left_collar -> right_collar data
            case 14: return 13; // right_collar -> left_collar data

            // Shoulders
            case 16: return 17; // left_shoulder -> right_shoulder data
            case 17: return 16; // right_shoulder -> left_shoulder data

            // Elbows
            case 18: return 19; // left_elbow -> right_elbow data
            case 19: return 18; // right_elbow -> left_elbow data

            // Wrists
            case 20: return 21; // left_wrist -> right_wrist data
            case 21: return 20; // right_wrist -> left_wrist data

            // Non-paired joints (pelvis, spine, neck, head)
            default: return jointIndex;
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
    }

    public void SetFrame(int frame)
    {
        if (motionData == null) return;
        currentFrame = Mathf.Clamp(frame, 0, motionData.num_frames - 1);
        ApplyFrame(currentFrame);
    }

    void Update()
    {
        if (!isPlaying || motionData == null) return;

        frameTimer += Time.deltaTime * speedMultiplier;

        if (frameTimer >= frameDuration)
        {
            frameTimer -= frameDuration;
            currentFrame++;

            if (currentFrame >= motionData.num_frames)
            {
                if (loop)
                {
                    currentFrame = 0;
                }
                else
                {
                    Stop();
                    return;
                }
            }

            ApplyFrame(currentFrame);
        }
    }

    void ApplyFrame(int frameIndex)
    {
        if (frameIndex < 0 || frameIndex >= motionData.num_frames) return;

        // Apply root translation (global position)
        if (applyTranslation && motionData.trans != null && frameIndex < motionData.trans.Length)
        {
            Vector3 translation = new Vector3(
                motionData.trans[frameIndex][0],
                motionData.trans[frameIndex][1],
                motionData.trans[frameIndex][2]
            );

            smplxRoot.localPosition = translation;
        }

        // Apply global orientation (root rotation)
        if (applyRootRotation && motionData.global_orient != null && frameIndex < motionData.global_orient.Length)
        {
            Vector3 globalAxisAngle = new Vector3(
                motionData.global_orient[frameIndex][0],
                motionData.global_orient[frameIndex][1],
                motionData.global_orient[frameIndex][2]
            );

            Quaternion globalRotation = AxisAngleToQuaternion(globalAxisAngle);

            // Apply to pelvis, not root container
            if (jointMap.ContainsKey("pelvis") && jointMap["pelvis"] != null)
            {
                jointMap["pelvis"].localRotation = globalRotation;
            }
        }

        // Apply body pose (21 joints, excluding root)
        ApplyBodyPose(frameIndex);

        // Apply hand poses if available and enabled
        if (animateHands)
        {
            ApplyHandPoses(frameIndex);
        }
    }

    void ApplyBodyPose(int frameIndex)
    {
        if (motionData.body_pose == null || frameIndex >= motionData.body_pose.Length)
            return;

        // Body pose has 63 values (21 joints ¡Á 3) for joints 1-21
        // Joint 0 (pelvis) rotation is handled by global_orient
        for (int i = 1; i < BODY_JOINT_NAMES.Length; i++)
        {
            string jointName = BODY_JOINT_NAMES[i];
            if (!jointMap.ContainsKey(jointName) || jointMap[jointName] == null)
                continue;

            // Get the swapped data index (left <-> right)
            int dataIndex = GetSwappedJointIndex(i);

            // body_pose array starts at index 0 for joint 1 (left_hip)
            int poseIndex = (dataIndex - 1) * 3;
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

    void ApplyHandPoses(int frameIndex)
    {
        // Swap hand data (left <-> right) for Unity SMPL-X compatibility
        float[][] leftHandData = motionData.right_hand_pose;
        float[][] rightHandData = motionData.left_hand_pose;

        // Left hand
        if (leftHandData != null && frameIndex < leftHandData.Length)
        {
            for (int i = 0; i < LEFT_HAND_JOINT_NAMES.Length; i++)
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

        // Right hand
        if (rightHandData != null && frameIndex < rightHandData.Length)
        {
            for (int i = 0; i < RIGHT_HAND_JOINT_NAMES.Length; i++)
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

    Quaternion AxisAngleToQuaternion(Vector3 axisAngle)
    {
        float angle = axisAngle.magnitude;

        if (angle < 0.0001f)
        {
            return Quaternion.identity;
        }

        Vector3 axis = axisAngle / angle;
        return Quaternion.AngleAxis(angle * Mathf.Rad2Deg, axis);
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

        GUILayout.BeginArea(new Rect(10, 10, 350, 200));
        GUILayout.Box("AMASS Motion Player", GUILayout.Width(340));

        GUILayout.Label($"Frame: {currentFrame + 1} / {motionData.num_frames}");
        GUILayout.Label($"Time: {(currentFrame / motionData.fps):F2}s / {(motionData.num_frames / motionData.fps):F2}s");
        GUILayout.Label($"FPS: {motionData.fps} | Speed: {speedMultiplier}x");
        GUILayout.Label($"Status: {(isPlaying ? "Playing" : "Paused")}");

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
        float newFrame = GUILayout.HorizontalSlider(currentFrame, 0, motionData.num_frames - 1, GUILayout.Width(330));
        if ((int)newFrame != currentFrame)
        {
            SetFrame((int)newFrame);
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
        if (smplxRoot != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(smplxRoot.position, 0.05f);
        }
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