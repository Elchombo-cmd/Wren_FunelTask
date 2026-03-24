using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SliderInteraction : MonoBehaviour
{
    [SerializeField] private Slider slider;
    [SerializeField] private TMP_Text valueText;
    [SerializeField] private bool showDecimalPoints = true;

    private void Reset()
    {
        slider = GetComponent<Slider>();
        valueText = GetComponentInChildren<TMP_Text>();
    }
    public void OnSliderValueChanged()
    {
        if (showDecimalPoints)
        {
            valueText.text = slider.value.ToString("F2");
        }
        else
        {
            valueText.text = Mathf.RoundToInt(slider.value).ToString();
        }
    }
}
