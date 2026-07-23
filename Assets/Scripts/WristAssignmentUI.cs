using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class WristAssignmentUI : MonoBehaviour
{
    [Header("Wrist UI")]
    public GameObject wristCanvas;
    public InputActionProperty toggleAction;

    [Header("UI Controls")]
    public Selectable shapeDropdown;
    public GameObject sizeSlider;
    public Graphic sizeText;
    public GameObject spawnButton;

    [Header("Spawn")]
    public Transform spawnPoint;
    public float defaultSpawnDistance = 1.2f;

    [Header("Size Range")]
    public float minSize = 0.2f;
    public float maxSize = 2f;

    private readonly List<GameObject> spawnedObjects = new List<GameObject>();
    private Slider resolvedSizeSlider;
    private Scrollbar resolvedSizeScrollbar;
    private Button resolvedSpawnButton;

    private void Reset()
    {
        AutoAssignControls();
    }

    private void OnValidate()
    {
        AutoAssignControls();
    }

    private void Awake()
    {
        AutoAssignControls();
    }

    private void OnEnable()
    {
        AutoAssignControls();

        if (toggleAction.action != null)
        {
            toggleAction.action.Enable();
            toggleAction.action.performed += ToggleUI;
        }

        resolvedSizeSlider = GetSizeSlider();
        if (resolvedSizeSlider != null)
        {
            resolvedSizeSlider.onValueChanged.RemoveListener(SetSelectedObjectSize);
            resolvedSizeSlider.onValueChanged.AddListener(SetSelectedObjectSize);
            SetSelectedObjectSize(resolvedSizeSlider.value);
        }
        else
        {
            resolvedSizeScrollbar = GetSizeScrollbar();
            if (resolvedSizeScrollbar != null)
            {
                resolvedSizeScrollbar.onValueChanged.RemoveListener(SetSizeFromScrollbar);
                resolvedSizeScrollbar.onValueChanged.AddListener(SetSizeFromScrollbar);
                SetSizeFromScrollbar(resolvedSizeScrollbar.value);
            }
        }

        resolvedSpawnButton = GetSpawnButton();
        if (resolvedSpawnButton != null)
        {
            resolvedSpawnButton.onClick.RemoveListener(SpawnSelectedObject);
            resolvedSpawnButton.onClick.AddListener(SpawnSelectedObject);
        }
    }

    private void OnDisable()
    {
        if (toggleAction.action != null)
            toggleAction.action.performed -= ToggleUI;

        if (resolvedSizeSlider != null)
            resolvedSizeSlider.onValueChanged.RemoveListener(SetSelectedObjectSize);

        if (resolvedSizeScrollbar != null)
            resolvedSizeScrollbar.onValueChanged.RemoveListener(SetSizeFromScrollbar);

        if (resolvedSpawnButton != null)
            resolvedSpawnButton.onClick.RemoveListener(SpawnSelectedObject);
    }

    public void SpawnSelectedObject()
    {
        PrimitiveType primitiveType = GetSelectedPrimitiveType();
        GameObject spawnedObject = GameObject.CreatePrimitive(primitiveType);
        spawnedObject.name = "Spawned " + primitiveType;

        Transform anchor = spawnPoint != null ? spawnPoint : Camera.main != null ? Camera.main.transform : transform;
        Vector3 spawnPosition = spawnPoint != null
            ? anchor.position
            : anchor.position + anchor.forward * defaultSpawnDistance;

        spawnedObject.transform.SetPositionAndRotation(spawnPosition, Quaternion.identity);
        spawnedObject.transform.localScale = Vector3.one * GetCurrentSize();

        Renderer renderer = spawnedObject.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.material = new Material(renderer.sharedMaterial);
            renderer.material.color = Random.ColorHSV(0f, 1f, 0.6f, 1f, 0.75f, 1f);
        }

        Rigidbody rigidbody = spawnedObject.AddComponent<Rigidbody>();
        rigidbody.mass = 1f;

        spawnedObject.AddComponent<XRGrabInteractable>();

        spawnedObjects.Add(spawnedObject);
    }

    public void SetSelectedObjectSize(float size)
    {
        size = Mathf.Max(0.01f, size);
        string sizeValue = size.ToString("0.00");

        if (sizeText is TMP_Text tmpText)
            tmpText.text = sizeValue;
        else if (sizeText is Text legacyText)
            legacyText.text = sizeValue;
    }

    public void SetSizeFromScrollbar(float normalizedSize)
    {
        SetSelectedObjectSize(Mathf.Lerp(minSize, maxSize, normalizedSize));
    }

    public void ToggleUI(InputAction.CallbackContext context)
    {
        ToggleUI();
    }

    public void ToggleUI()
    {
        if (wristCanvas != null)
            wristCanvas.SetActive(!wristCanvas.activeSelf);
    }

    public void ShowUI()
    {
        if (wristCanvas != null)
            wristCanvas.SetActive(true);
    }

    public void HideUI()
    {
        if (wristCanvas != null)
            wristCanvas.SetActive(false);
    }

    public void ClearSpawnedObjects()
    {
        foreach (GameObject spawnedObject in spawnedObjects)
        {
            if (spawnedObject != null)
                Destroy(spawnedObject);
        }

        spawnedObjects.Clear();
    }

    private PrimitiveType GetSelectedPrimitiveType()
    {
        int selectedIndex = 0;

        if (shapeDropdown is TMP_Dropdown tmpDropdown)
            selectedIndex = tmpDropdown.value;
        else if (shapeDropdown is Dropdown legacyDropdown)
            selectedIndex = legacyDropdown.value;

        switch (selectedIndex)
        {
            case 1:
                return PrimitiveType.Sphere;
            case 2:
                return PrimitiveType.Capsule;
            default:
                return PrimitiveType.Cube;
        }
    }

    private float GetCurrentSize()
    {
        Slider slider = GetSizeSlider();
        if (slider != null)
            return slider.value;

        Scrollbar scrollbar = GetSizeScrollbar();
        if (scrollbar != null)
            return Mathf.Lerp(minSize, maxSize, scrollbar.value);

        return 1f;
    }

    private void AutoAssignControls()
    {
        Transform searchRoot = wristCanvas != null ? wristCanvas.transform : transform;

        if (shapeDropdown == null)
        {
            TMP_Dropdown tmpDropdown = searchRoot.GetComponentInChildren<TMP_Dropdown>(true);
            if (tmpDropdown != null)
                shapeDropdown = tmpDropdown;
            else
                shapeDropdown = searchRoot.GetComponentInChildren<Dropdown>(true);
        }

        if (sizeSlider == null)
        {
            Slider foundSlider = FindByName<Slider>(searchRoot, "size", "scale");
            if (foundSlider == null)
                foundSlider = searchRoot.GetComponentInChildren<Slider>(true);

            if (foundSlider != null)
            {
                sizeSlider = foundSlider.gameObject;
            }
            else
            {
                Scrollbar foundScrollbar = FindByName<Scrollbar>(searchRoot, "size", "scale", "scrollbar");
                if (foundScrollbar == null)
                    foundScrollbar = searchRoot.GetComponentInChildren<Scrollbar>(true);

                if (foundScrollbar != null)
                    sizeSlider = foundScrollbar.gameObject;
            }
        }

        if (sizeText == null)
        {
            TMP_Text tmpText = FindByName<TMP_Text>(searchRoot, "size", "scale");
            if (tmpText != null)
                sizeText = tmpText;
            else
            {
                Text legacyText = FindByName<Text>(searchRoot, "size", "scale");
                sizeText = legacyText;
            }
        }

        if (spawnButton == null)
        {
            Button foundButton = FindByName<Button>(searchRoot, "spawn", "create");
            if (foundButton == null)
                foundButton = searchRoot.GetComponentInChildren<Button>(true);

            if (foundButton != null)
                spawnButton = foundButton.gameObject;
        }
    }

    private Slider GetSizeSlider()
    {
        if (sizeSlider == null)
            return null;

        Slider slider = sizeSlider.GetComponent<Slider>();
        if (slider != null)
            return slider;

        slider = sizeSlider.GetComponentInParent<Slider>(true);
        if (slider != null)
            return slider;

        return sizeSlider.GetComponentInChildren<Slider>(true);
    }

    private Scrollbar GetSizeScrollbar()
    {
        if (sizeSlider == null)
            return null;

        Scrollbar scrollbar = sizeSlider.GetComponent<Scrollbar>();
        if (scrollbar != null)
            return scrollbar;

        scrollbar = sizeSlider.GetComponentInParent<Scrollbar>(true);
        if (scrollbar != null)
            return scrollbar;

        return sizeSlider.GetComponentInChildren<Scrollbar>(true);
    }

    private Button GetSpawnButton()
    {
        if (spawnButton == null)
            return null;

        Button button = spawnButton.GetComponent<Button>();
        if (button != null)
            return button;

        button = spawnButton.GetComponentInParent<Button>(true);
        if (button != null)
            return button;

        return spawnButton.GetComponentInChildren<Button>(true);
    }

    private static T FindByName<T>(Transform root, params string[] keywords) where T : Component
    {
        if (root == null)
            return null;

        T[] components = root.GetComponentsInChildren<T>(true);
        foreach (T component in components)
        {
            string objectName = component.gameObject.name.ToLowerInvariant();
            foreach (string keyword in keywords)
            {
                if (objectName.Contains(keyword.ToLowerInvariant()))
                    return component;
            }
        }

        return null;
    }
}
