using UnityEngine;
using UnityEngine.UI;

public class FunnelUIManager : MonoBehaviour
{
    public FunnelGenerator funnel;

    [Header("UIElements")]
    public Canvas Canvas;

    [Header("Sliders")]
    public Slider topRadiusSlider;
    public Slider bottomRadiusSlider;
    public Slider coneHeightSlider;
    public Slider tubeHeightSlider;
    public Slider thicknessSlider;
    public Slider segmentsSlider;
    public Slider textureScaleSlider;

    [Header("Buttons")]
    public Button SaveButton;
    public Button LoadButton;

    void Start()
    {
        // Initialize slider values
        topRadiusSlider.value = funnel.topRadius;
        bottomRadiusSlider.value = funnel.bottomRadius;
        coneHeightSlider.value = funnel.coneHeight;
        tubeHeightSlider.value = funnel.tubeHeight;
        thicknessSlider.value = funnel.thickness;
        segmentsSlider.value = funnel.segments;
        textureScaleSlider.value = funnel.textureScale;

        // Add listeners
        topRadiusSlider.onValueChanged.AddListener(OnTopRadiusChanged);
        bottomRadiusSlider.onValueChanged.AddListener(OnBottomRadiusChanged);
        coneHeightSlider.onValueChanged.AddListener(OnConeHeightChanged);
        tubeHeightSlider.onValueChanged.AddListener(OnTubeHeightChanged);
        thicknessSlider.onValueChanged.AddListener(OnThicknessChanged);
        segmentsSlider.onValueChanged.AddListener(OnSegmentsChanged);
        textureScaleSlider.onValueChanged.AddListener(OnTextureScaleChanged);

        //SaveButton.onClick.AddListener(funnel.Save);
        //LoadButton.onClick.AddListener(funnel.Load);
    }

    public void OnTopRadiusChanged(float value)
    {
        funnel.topRadius = value;
        funnel.GenerateMesh();
    }

    public void OnBottomRadiusChanged(float value)
    {
        funnel.bottomRadius = value;
        funnel.GenerateMesh();
    }

    public void OnConeHeightChanged(float value)
    {
        funnel.coneHeight = value;
        funnel.GenerateMesh();
    }

    public void OnTubeHeightChanged(float value)
    {
        funnel.tubeHeight = value;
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
        funnel.textureScale = value;
        funnel.ApplyTextureScale();
    }

}