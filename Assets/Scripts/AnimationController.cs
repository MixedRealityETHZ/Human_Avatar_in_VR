using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AnimationController : MonoBehaviour
{
    [SerializeField] private AMASSMotionPlayer smplxModel;

    [Header("Best Animations (8 slots)")]
    [SerializeField] private List<TextAsset> bestAnimations = new List<TextAsset>(8);

    [Header("Reset Settings")]
    [SerializeField] private Vector3 initialPosition = Vector3.zero;
    [SerializeField] private Quaternion initialRotation = Quaternion.identity;
    [SerializeField] private bool resetPositionOnChange = true;

    private string currentMotion;
    private Transform pelvisTransform;

    void Start()
    {
        // initialize list with 8 empty slots if needed
        while (bestAnimations.Count < 8)
        {
            bestAnimations.Add(null);
        }

        // find the pelvis transform (the actual root joint of the SMPLX model)
        if (smplxModel != null && smplxModel.smplxRoot != null)
        {
            pelvisTransform = FindPelvisTransform(smplxModel.smplxRoot);

            if (pelvisTransform != null)
            {
                initialPosition = pelvisTransform.position;
                initialRotation = pelvisTransform.rotation;
                Debug.Log($"[AnimationController] Captured initial position from pelvis: {initialPosition}");
            }
            else
            {
                Debug.LogWarning("[AnimationController] Could not find pelvis transform!");
            }
        }
    }

    private Transform FindPelvisTransform(Transform root)
    {
        // Search for the pelvis joint in the hierarchy
        Transform[] allTransforms = root.GetComponentsInChildren<Transform>();
        foreach (Transform t in allTransforms)
        {
            if (t.name == "pelvis")
            {
                return t;
            }
        }
        return null;
    }

    // called by RadialSelection.ConfirmSelection(index)
    public void SelectAnimation(int index)
    {
        if (index < 0 || index >= bestAnimations.Count)
        {
            Debug.LogWarning($"Animation index {index} out of range");
            return;
        }

        TextAsset selectedAnimation = bestAnimations[index];

        if (selectedAnimation == null)
        {
            Debug.LogWarning($"No animation assigned at index {index}");
            return;
        }

        Debug.Log($"Selected animation at index {index}: {selectedAnimation.name}");
        ChangeAnimation(selectedAnimation);
    }

    // can be called from UIController or SelectAnimation
    public void ChangeAnimation(TextAsset motionJsonFile)
    {
        if (motionJsonFile == null)
        {
            Debug.LogWarning("Motion JSON file is null");
            return;
        }

        if (smplxModel == null)
        {
            Debug.LogError("SMPLX Model reference is missing!");
            return;
        }

        Debug.Log($"ChangeAnimation called: {motionJsonFile.name}");

        // reset position and rotation to initial values
        if (resetPositionOnChange && pelvisTransform != null)
        {
            pelvisTransform.position = initialPosition;
            pelvisTransform.rotation = initialRotation;
            Debug.Log($"Reset pelvis to initial position: {initialPosition}");
        }

        currentMotion = motionJsonFile.name;

        smplxModel.motionJsonFile = motionJsonFile;
        smplxModel.LoadMotionData(motionJsonFile.text);
        smplxModel.Play();
    }

    // overload for string path (for backward compatibility with UIController)
    public void ChangeAnimation(string motionPath)
    {
        if (string.IsNullOrEmpty(motionPath))
        {
            Debug.LogWarning("Motion path is null or empty");
            return;
        }

        Debug.Log($"ChangeAnimation called with path: {motionPath}");

        string finalPath = motionPath.Replace("Assets/Resources/", "");
        finalPath = finalPath.Replace(".json", "");
        Debug.Log($"Final path: {finalPath}");

        TextAsset textAsset = Resources.Load(finalPath, typeof(TextAsset)) as TextAsset;

        if (textAsset == null)
        {
            Debug.LogWarning($"Could not load text asset at path: {finalPath}");
            return;
        }

        Debug.Log($"Text asset loaded: {textAsset.name}");

        ChangeAnimation(textAsset);
    }

    public string GetCurrentMotion()
    {
        return currentMotion;
    }

    public int GetAnimationCount()
    {
        return bestAnimations.Count;
    }

    // Reload the current animation from the beginning and reset position
    public void ReloadCurrentAnimation()
    {
        if (smplxModel == null || smplxModel.motionJsonFile == null)
        {
            Debug.LogWarning("[AnimationController] Cannot reload - no animation loaded");
            return;
        }

        Debug.Log($"[AnimationController] Reloading current animation: {smplxModel.motionJsonFile.name}");

        // Reset position to initial
        if (pelvisTransform != null)
        {
            pelvisTransform.position = initialPosition;
            pelvisTransform.rotation = initialRotation;
            Debug.Log($"[AnimationController] Reset pelvis to initial position: {initialPosition}");
        }

        // Reload the animation from frame 0
        smplxModel.LoadMotionData(smplxModel.motionJsonFile.text);
        smplxModel.Play();
    }
}