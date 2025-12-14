using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class MaterialHueBlue : MonoBehaviour
{
    [Header("Hue Range (Blue tones)")]
    [Range(0f, 1f)]
    public float minHue = 0.55f;  // Light blue
    [Range(0f, 1f)]
    public float maxHue = 0.65f;  // Lighter blue/cyan

    [Range(0.01f, 0.5f)]
    public float hueSpeed = 0.02f; // lower = slower color shift

    [Header("Base Color Settings")]
    [Range(0f, 1f)]
    public float saturation = 0.52f;
    [Range(0f, 1f)]
    public float brightness = 0.79f;

    private Material material;
    private float hue;
    private bool increasing = true;  // Direction of hue change

    void Start()
    {
        // Get the material instance
        Renderer renderer = GetComponent<Renderer>();
        material = renderer.material;

        // Start at minimum hue
        hue = minHue;
    }

    void Update()
    {
        // Ping-pong between minHue and maxHue
        if (increasing)
        {
            hue += hueSpeed * Time.deltaTime;
            if (hue >= maxHue)
            {
                hue = maxHue;
                increasing = false;  // Switch direction
            }
        }
        else
        {
            hue -= hueSpeed * Time.deltaTime;
            if (hue <= minHue)
            {
                hue = minHue;
                increasing = true;  // Switch direction
            }
        }

        // Convert HSV to RGB and apply to material
        Color color = Color.HSVToRGB(hue, saturation, brightness);

        // Update the material color
        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", color);
        }
    }

    void OnDestroy()
    {
        // Clean up the material instance
        if (material != null)
        {
            Destroy(material);
        }
    }
}