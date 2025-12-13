using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MaterialController : MonoBehaviour
{
    [Header("Model Reference")]
    [SerializeField] private AMASSMotionPlayer smplxModel;

    [Header("Available Materials")]
    [Tooltip("List of materials to choose from (drag from Assets/SMPLX/Materials/)")]
    [SerializeField] private List<Material> availableMaterials = new List<Material>();

    [Header("Settings")]
    [Tooltip("Use sharedMaterial (affects all instances) instead of material (creates instance)")]
    [SerializeField] private bool useSharedMaterial = false;

    private SkinnedMeshRenderer meshRenderer;
    private int currentMaterialIndex = -1;

    void Start()
    {
        InitializeRenderer();
    }

    private void InitializeRenderer()
    {
        if (meshRenderer != null) return; // Already initialized

        // Get the SkinnedMeshRenderer from the SMPLX component
        if (smplxModel == null)
        {
            Debug.LogError("[MaterialController] SMPLX Model reference is missing!");
            return;
        }

        if (smplxModel.smplxComponent == null)
        {
            Debug.LogError("[MaterialController] SMPLX Model has no SMPLX component!");
            return;
        }

        meshRenderer = smplxModel.smplxComponent.GetComponentInChildren<SkinnedMeshRenderer>();

        if (meshRenderer == null)
        {
            Debug.LogError("[MaterialController] SkinnedMeshRenderer not found on SMPLX model!");
        }
        else
        {
            Debug.Log($"[MaterialController] Initialized with {availableMaterials.Count} materials. Current material: {meshRenderer.sharedMaterial?.name}");
        }
    }

    /// <summary>
    /// Change the material by index. Can be called from UI buttons or radial selection.
    /// </summary>
    public void SelectMaterial(int index)
    {
        // Ensure renderer is initialized
        if (meshRenderer == null)
        {
            InitializeRenderer();
        }

        if (index < 0 || index >= availableMaterials.Count)
        {
            Debug.LogWarning($"[MaterialController] Material index {index} out of range (0-{availableMaterials.Count - 1})");
            return;
        }

        Material selectedMaterial = availableMaterials[index];

        if (selectedMaterial == null)
        {
            Debug.LogWarning($"[MaterialController] No material assigned at index {index}");
            return;
        }

        Debug.Log($"[MaterialController] Attempting to apply material at index {index}: {selectedMaterial.name}");
        ApplyMaterial(index);
    }

    /// <summary>
    /// Apply the material at the given index to the SMPLX model
    /// </summary>
    private void ApplyMaterial(int index)
    {
        if (meshRenderer == null)
        {
            Debug.LogError("[MaterialController] MeshRenderer is null! Cannot apply material.");
            return;
        }

        Material mat = availableMaterials[index];

        if (mat == null)
        {
            Debug.LogWarning($"[MaterialController] Material at index {index} is null");
            return;
        }

        Debug.Log($"[MaterialController] Applying material '{mat.name}' to renderer '{meshRenderer.gameObject.name}'");

        // Apply the material
        if (useSharedMaterial)
        {
            // Changes the shared material asset (affects all instances using this material)
            meshRenderer.sharedMaterial = mat;
            Debug.Log($"[MaterialController] Successfully applied shared material: {mat.name}");
        }
        else
        {
            // Creates a material instance for this object only (runtime only)
            meshRenderer.material = mat;
            Debug.Log($"[MaterialController] Successfully applied material instance: {mat.name}");
        }

        currentMaterialIndex = index;
    }

    /// <summary>
    /// Cycle to the next material in the list
    /// </summary>
    public void NextMaterial()
    {
        if (availableMaterials.Count == 0) return;

        int nextIndex = (currentMaterialIndex + 1) % availableMaterials.Count;
        SelectMaterial(nextIndex);
    }

    /// <summary>
    /// Cycle to the previous material in the list
    /// </summary>
    public void PreviousMaterial()
    {
        if (availableMaterials.Count == 0) return;

        int prevIndex = currentMaterialIndex - 1;
        if (prevIndex < 0) prevIndex = availableMaterials.Count - 1;
        SelectMaterial(prevIndex);
    }

    public int GetCurrentMaterialIndex()
    {
        return currentMaterialIndex;
    }

    public int GetMaterialCount()
    {
        return availableMaterials.Count;
    }
}
