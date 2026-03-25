using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.IO;

public class FunnelUIManager : MonoBehaviour
{
    public CreateFunnel funnel;

    [Header("UIElements")]
    public Canvas Canvas;

    [Header("File Management")]
    public TMP_InputField fileNameInput;

    [Header("Sliders")]
    public Slider topRadiusSlider;
    public Slider ConnectionRadiusSlider;
    public Slider bottomRadiusSlider;
    public Slider cy1_HeightSlider;
    public Slider cy2_HeightSlider;
    public Slider thicknessSlider;
    public Slider segmentsSlider;
    public Slider textureScaleSlider;

    [Header("Buttons")]
    public Button SaveButton;
    public Button LoadButton;

    private string outputDirectory;

    void Start()
    {
        // Initialize the output directory
        InitializeOutputDirectory();

        // Initialize slider values
        topRadiusSlider.value = funnel.cy1_topDiameter;
        ConnectionRadiusSlider.value = funnel.ConnectionDiameter;
        bottomRadiusSlider.value = funnel.cy2_bottomDiameter;
        cy1_HeightSlider.value = funnel.cy1_height;
        cy2_HeightSlider.value = funnel.cy2_height;
        thicknessSlider.value = funnel.thickness;
        segmentsSlider.value = funnel.segments;
        textureScaleSlider.value = funnel.textureScale;

        // Add slider listeners
        topRadiusSlider.onValueChanged.AddListener(OnTopRadiusChanged);
        ConnectionRadiusSlider.onValueChanged.AddListener(OnConnectionRadiusChanged);
        bottomRadiusSlider.onValueChanged.AddListener(OnBottomRadiusChanged);
        cy1_HeightSlider.onValueChanged.AddListener(Oncy1_HeightChanged);
        cy2_HeightSlider.onValueChanged.AddListener(Oncy2_HeightChanged);
        thicknessSlider.onValueChanged.AddListener(OnThicknessChanged);
        segmentsSlider.onValueChanged.AddListener(OnSegmentsChanged);
        textureScaleSlider.onValueChanged.AddListener(OnTextureScaleChanged);

        // Add button listeners
        SaveButton.onClick.AddListener(OnSaveClicked);
        LoadButton.onClick.AddListener(OnLoadClicked);

        // Set default file name
        fileNameInput.text = "FunnelConfig";
    }

    /// <summary>
    /// Initializes the output directory, creating it if it doesn't exist
    /// </summary>
    private void InitializeOutputDirectory()
    {
        // Get the directory where the game executable is located
        string gameDirectory = new DirectoryInfo(Application.dataPath).Parent.FullName;
        outputDirectory = Path.Combine(gameDirectory, "output");

        // Create the directory if it doesn't exist
        if (!Directory.Exists(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
            Debug.Log($"Created output directory: {outputDirectory}");
        }
        else
        {
            Debug.Log($"Output directory already exists: {outputDirectory}");
        }
    }

    /// <summary>
    /// Called when the Save button is clicked
    /// </summary>
    public void OnSaveClicked()
    {
        string fileName = fileNameInput.text.Trim();

        if (string.IsNullOrEmpty(fileName))
        {
            Debug.LogWarning("File name cannot be empty. Please enter a file name.");
            return;
        }

        // Build file paths using the output directory
        string meshObjPath = Path.Combine(outputDirectory, fileName + ".obj");
        string jsonPath = Path.Combine(outputDirectory, fileName + ".json");

        // Save configuration
        funnel.SaveCurrentConfiguration(meshObjPath, jsonPath);
        Debug.Log($"Configuration saved: {fileName}");
    }

    /// <summary>
    /// Called when the Load button is clicked
    /// </summary>
    public void OnLoadClicked()
    {
        string fileName = fileNameInput.text.Trim();

        if (string.IsNullOrEmpty(fileName))
        {
            Debug.LogWarning("File name cannot be empty. Please enter a file name.");
            return;
        }

        // Build file path
        string persistentPath = Application.persistentDataPath;
        string jsonPath = Path.Combine(outputDirectory, fileName + ".json");

        // Check if the file exists before attempting to load
        if (!File.Exists(jsonPath))
        {
            Debug.LogError($"File not found: {jsonPath}");
            return;
        }

        // Load configuration
        funnel.LoadConfiguration(jsonPath);
        Debug.Log($"Configuration loaded: {fileName}");

        // Update UI sliders to reflect loaded values
        UpdateSlidersFromFunnel();
    }

    /// <summary>
    /// Updates all UI sliders to match current funnel values
    /// </summary>
    private void UpdateSlidersFromFunnel()
    {
        topRadiusSlider.value = funnel.cy1_topDiameter;
        ConnectionRadiusSlider.value = funnel.ConnectionDiameter;
        bottomRadiusSlider.value = funnel.cy2_bottomDiameter;
        cy1_HeightSlider.value = funnel.cy1_height;
        cy2_HeightSlider.value = funnel.cy2_height;
        thicknessSlider.value = funnel.thickness;
        segmentsSlider.value = funnel.segments;
        textureScaleSlider.value = funnel.textureScale;
    }

    public void OnTopRadiusChanged(float value)
    {
        funnel.cy1_topDiameter = value;
        funnel.GenerateMesh();
    }

    public void OnConnectionRadiusChanged(float value)
    {
        funnel.ConnectionDiameter = value;
        funnel.GenerateMesh();
    }

    public void OnBottomRadiusChanged(float value)
    {
        funnel.cy2_bottomDiameter = value;
        funnel.GenerateMesh();
    }

    public void Oncy1_HeightChanged(float value)
    {
        funnel.cy1_height = value;
        funnel.GenerateMesh();
    }

    public void Oncy2_HeightChanged(float value)
    {
        funnel.cy2_height = value;
        funnel.GenerateMesh();
    }

    public void OnThicknessChanged(float value)
    {
        funnel.thickness = value;
        funnel.GenerateMesh();
    }

    public void OnSegmentsChanged(float value)
    {
        funnel.segments = ((int)value);
        funnel.GenerateMesh();
    }

    public void OnTextureScaleChanged(float value)
    {
        funnel.ApplyTextureScale(value);
        Debug.Log($"Texture scale changed to: {value}");
    }
}