using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class AMASSFrame
{
    public int frame_id;
    public List<float> poses;  // 156 values for SMPL+H
    public List<float> trans;  // 3 values (x, y, z)
}

[System.Serializable]
public class AMASSAnimation
{
    public int num_frames;
    public float frame_rate;
    public List<float> betas;  // Body shape parameters
    public List<AMASSFrame> frames;
}

public class SMPLXAnimator : MonoBehaviour
{
    [Header("Animation Data")]
    public TextAsset animationJson;

    [Header("SMPL-X Model")]
    public Transform rootBone;  // The root bone of your SMPL-X rig

    [Header("Playback")]
    public bool playOnStart = true;
    public bool loop = true;

    private AMASSAnimation animData;
    private int currentFrame = 0;
    private float timer = 0f;
    private float frameTime;
    private Transform[] bones;

    void Start()
    {
        // Load the animation data
        if (animationJson != null)
        {
            LoadAnimation();

            // Cache bone transforms
            CacheBones();

            if (playOnStart)
            {
                Play();
            }
        }
        else
        {
            Debug.LogError("No animation JSON assigned!");
        }
    }

    void LoadAnimation()
    {
        animData = JsonUtility.FromJson<AMASSAnimation>(animationJson.text);
        frameTime = 1f / animData.frame_rate;

        Debug.Log($"Loaded animation: {animData.num_frames} frames at {animData.frame_rate} fps");
    }

    void CacheBones()
    {
        // Get all bones in the SMPL-X hierarchy
        bones = rootBone.GetComponentsInChildren<Transform>();
        Debug.Log($"Found {bones.Length} bones");
    }

    void Update()
    {
        if (animData == null || animData.frames == null) return;

        timer += Time.deltaTime;

        // Check if we need to advance to next frame
        if (timer >= frameTime)
        {
            timer = 0f;
            currentFrame++;

            // Handle looping
            if (currentFrame >= animData.num_frames)
            {
                if (loop)
                {
                    currentFrame = 0;
                }
                else
                {
                    currentFrame = animData.num_frames - 1;
                    return;
                }
            }

            // Apply the current frame
            ApplyFrame(animData.frames[currentFrame]);
        }
    }

    void ApplyFrame(AMASSFrame frame)
    {
        // Apply global translation
        if (frame.trans != null && frame.trans.Count == 3)
        {
            Vector3 translation = new Vector3(
                frame.trans[0],
                frame.trans[1],
                frame.trans[2]
            );
            rootBone.localPosition = translation;
        }

        // Apply pose rotations
        // Note: This is simplified - you'll need to match AMASS bone order
        // to your SMPL-X rig bone order
        if (frame.poses != null)
        {
            ApplyPoseRotations(frame.poses);
        }
    }

    void ApplyPoseRotations(List<float> poses)
    {
        // AMASS poses are in axis-angle format
        // Each joint has 3 values (axis-angle rotation)
        // Total: 52 joints * 3 = 156 values for SMPL+H

        int numJoints = poses.Count / 3;

        for (int i = 0; i < numJoints && i < bones.Length; i++)
        {
            // Get axis-angle values
            Vector3 axisAngle = new Vector3(
                poses[i * 3],
                poses[i * 3 + 1],
                poses[i * 3 + 2]
            );

            // Convert axis-angle to quaternion
            Quaternion rotation = AxisAngleToQuaternion(axisAngle);

            // Apply rotation to bone
            if (i < bones.Length)
            {
                bones[i].localRotation = rotation;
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

        Vector3 axis = axisAngle.normalized;
        return Quaternion.AngleAxis(angle * Mathf.Rad2Deg, axis);
    }

    public void Play()
    {
        currentFrame = 0;
        timer = 0f;
        enabled = true;
    }

    public void Pause()
    {
        enabled = false;
    }

    public void Stop()
    {
        currentFrame = 0;
        timer = 0f;
        enabled = false;
    }
}
