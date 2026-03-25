using UnityEngine;
using UnityEngine.UI;

public class FunnelUIManager : MonoBehaviour
{
    public CreateFunnel funnel;

    [Header("UIElements")]
    public Canvas Canvas;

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

    void Start()
    {
        // Initialize slider values
        topRadiusSlider.value = funnel.cy1_topDiameter;
        ConnectionRadiusSlider.value = funnel.ConnectionDiameter;
        bottomRadiusSlider.value = funnel.cy2_bottomDiameter;
        cy1_HeightSlider.value = funnel.cy1_height;
        cy2_HeightSlider.value = funnel.cy2_height;
        thicknessSlider.value = funnel.thickness;
        segmentsSlider.value = funnel.segments;
        //textureScaleSlider.value = funnel.textureScale;

        // Add listeners
        topRadiusSlider.onValueChanged.AddListener(OnTopRadiusChanged);
        ConnectionRadiusSlider.onValueChanged.AddListener(OnConnectionRadiusChanged);
        bottomRadiusSlider.onValueChanged.AddListener(OnBottomRadiusChanged);
        cy1_HeightSlider.onValueChanged.AddListener(Oncy1_HeightChanged);
        cy2_HeightSlider.onValueChanged.AddListener(Oncy2_HeightChanged);
        thicknessSlider.onValueChanged.AddListener(OnThicknessChanged);
        segmentsSlider.onValueChanged.AddListener(OnSegmentsChanged);
        //textureScaleSlider.onValueChanged.AddListener(OnTextureScaleChanged);

        //SaveButton.onClick.AddListener(funnel.Save);
        //LoadButton.onClick.AddListener(funnel.Load);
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
        //funnel.textureScale = value;
        //funnel.ApplyTextureScale();
    }

}