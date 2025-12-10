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

    void Start()
    {
        // initialize list with 8 empty slots if needed
        while (bestAnimations.Count < 8)
        {
            bestAnimations.Add(null);
        }

        // store initial position and rotation
        if (smplxModel != null)
        {
            initialPosition = smplxModel.transform.position;
            initialRotation = smplxModel.transform.rotation;
        }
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
        if (resetPositionOnChange)
        {
            smplxModel.transform.position = initialPosition;
            smplxModel.transform.rotation = initialRotation;
            Debug.Log($"Reset model to initial position: {initialPosition}");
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
}