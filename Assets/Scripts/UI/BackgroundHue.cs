using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class BackgroundHue : MonoBehaviour
{
    [Range(0.01f, 0.5f)]
    public float hueSpeed = 0.02f; // lower = slower color shift

    private Camera cam;
    private float hue;

    void Start()
    {
        cam = GetComponent<Camera>();
        hue = Random.value;
    }

    void Update()
    {
        hue += hueSpeed * Time.deltaTime;
        if (hue > 1f) hue -= 1f; // wrap around

        Color color = Color.HSVToRGB(hue, 0.52f, 0.79f); // tweak saturation/brightness as you like
        cam.backgroundColor = color;
    }
}

