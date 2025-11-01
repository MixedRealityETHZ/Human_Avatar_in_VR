using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class RadialSelection : MonoBehaviour
{
    public GameObject radialPrefab;
    public Transform radialPartCanvas;
    public float spacing = 10;

    public Color highlightColor = new Color(0.133f, 0.341f, 0.478f); // #22577A
    public Color normalColor = new Color(0.533f, 0.812f, 1f);

    [Header("Text Settings")]
    public TMP_FontAsset font;
    public float fontSize = 24f;
    public Color textColor = Color.white;

    private int selectedIndex = -1;
    private int itemNum = 8;
    private List<GameObject> spawnedItems = new List<GameObject>();
    private List<GameObject> spawnedTexts = new List<GameObject>();
    private float textRadiusRatio = 0.8f; 


    void Start()
    {
        //SpawnRadialPart();
    }
    void Update()
    {
        // show menu while space is held
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            SpawnRadialPart();
            SetMenuVisible(true);
        }

        // hide menu on release
        if (Keyboard.current.spaceKey.wasReleasedThisFrame)
        {
            if (selectedIndex != -1)
            {
                ConfirmSelection(selectedIndex);
            }

            SetMenuVisible(false);
            selectedIndex = -1;
        }

        // only allow selection when menu is open
        if (radialPartCanvas.gameObject.activeSelf)
            KeyboardSelect();
    }

    void SetMenuVisible(bool visible)
    {
        radialPartCanvas.gameObject.SetActive(visible);
    }

    public void SpawnRadialPart()
    {
        foreach (var item in spawnedItems)
        {
            Destroy(item);
        }
        spawnedItems.Clear();

        foreach (var text in spawnedTexts)
        {
            Destroy(text);
        }
        spawnedTexts.Clear();

        RectTransform canvasRect = radialPartCanvas.GetComponent<RectTransform>();
        float canvasRadius = canvasRect.rect.height / 2f;

        for (int i = 0; i < itemNum; i++)
        {
            float angle = - i * 360f / itemNum + ((360f / itemNum - spacing) / 2f);
            Vector3 radialPartEulerAngle = new Vector3(0, 0, angle);

            GameObject spawnedRadialItem = Instantiate(radialPrefab, radialPartCanvas);
            spawnedRadialItem.transform.position = radialPartCanvas.position;
            spawnedRadialItem.transform.localEulerAngles = radialPartEulerAngle;

            Image img = spawnedRadialItem.GetComponent<Image>();
            img.fillAmount = 1 / (float)itemNum - (spacing / 360);
            img.color = normalColor;

            spawnedItems.Add(spawnedRadialItem);

            // Crea il testo per questo elemento
            GameObject textObj = new GameObject($"Text_{i}");
            textObj.transform.SetParent(radialPartCanvas, false);

            TextMeshProUGUI textComponent = textObj.AddComponent<TextMeshProUGUI>();
            textComponent.text = i.ToString();
            textComponent.fontSize = fontSize;
            textComponent.color = textColor;
            textComponent.alignment = TextAlignmentOptions.Center;

            if (font != null)
                textComponent.font = font;

            // Calcola la posizione del testo
            // L'angolo del centro dell'elemento (senza offset iniziale)
            float centerAngle = i * 360f / itemNum;
            float angleRad = centerAngle * Mathf.Deg2Rad;

            // Posiziona il testo al raggio specificato
            float textRadius = canvasRadius * textRadiusRatio;
            Vector2 textPos = new Vector2(
                Mathf.Sin(angleRad) * textRadius,
                Mathf.Cos(angleRad) * textRadius
            );

            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchoredPosition = textPos;
            textRect.sizeDelta = new Vector2(100, 50);

            // Il testo rimane sempre dritto (non ruota con l'elemento)
            textRect.localRotation = Quaternion.identity;

            spawnedTexts.Add(textObj);
        }
    }
    void KeyboardSelect()
    {
        Vector2 inputDir = Vector2.zero;

        if (Keyboard.current.wKey.isPressed) inputDir.y += 1;
        if (Keyboard.current.xKey.isPressed) inputDir.y -= 1;
        if (Keyboard.current.dKey.isPressed) inputDir.x += 1;
        if (Keyboard.current.aKey.isPressed) inputDir.x -= 1;

        if (Keyboard.current.qKey.isPressed) inputDir += new Vector2(-1, 1);
        if (Keyboard.current.eKey.isPressed) inputDir += new Vector2(1, 1);
        if (Keyboard.current.zKey.isPressed) inputDir += new Vector2(-1, -1);
        if (Keyboard.current.cKey.isPressed) inputDir += new Vector2(1, -1);

        if (inputDir.sqrMagnitude > 0.1f)
        {
            float angle = Mathf.Atan2(inputDir.x, inputDir.y) * Mathf.Rad2Deg;
            if (angle < 0) angle += 360f;

            float anglePerItem = 360f / itemNum;
            int index = Mathf.RoundToInt(angle / anglePerItem) % itemNum;

            Debug.Log($"InputDir: {inputDir}, Angle: {angle:F1}°, Index: {index}");

            if (index != selectedIndex)
            {
                HighlightItem(index);
                selectedIndex = index;
            }
        }
        else if (selectedIndex != -1)
        {
            HighlightItem(-1);
            selectedIndex = -1;
        }
    }

    void HighlightItem(int index)
    {
        if (itemNum == 0) return;

        for (int i = 0; i < itemNum; i++)
        {
            Image img = spawnedItems[i].GetComponent<Image>();
            img.color = (i == index && index != -1) ? highlightColor : normalColor;
        }
    }


    void ConfirmSelection(int index)
    {
        Debug.Log($"Animation picked! {index}");
    }

}