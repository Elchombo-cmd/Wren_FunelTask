using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ToggleMenu : MonoBehaviour
{
    [Header("Setup")]
    [SerializeField] private RectTransform sideBar;
    [SerializeField] private Toggle toggleButton;
    [SerializeField] private TMP_Text toggleButtonText;


    [Header("Size Controls")]
    [SerializeField] private int collasedWidth = 90;
    [SerializeField] private int ExpandedWidth = 300;

    [Header("Animation controls")]
    [SerializeField] private bool instantChange;
    [SerializeField] private AnimationCurve easingCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [SerializeField] private float animationDuration = 0.3f;

    [Header("Testing")]
    [SerializeField] private bool testingActive;
    [SerializeField] private bool setToggleTo;

    private Coroutine _animationRoutine;
    private RectTransform _toggleButtonRect;

    private void Reset()
    {
        sideBar = GetComponent<RectTransform>();
        toggleButton = GetComponentInChildren<Toggle>();
    }

    private void Awake()
    {
        testingActive = false;
        _toggleButtonRect = toggleButton.GetComponent<RectTransform>();
        toggleButton.onValueChanged.AddListener(OnToggleValueChanged);
    }

    private void OnDestroy()
    {
        toggleButton.onValueChanged.RemoveListener(OnToggleValueChanged);
    }

    private void OnValidate()
    {
        if (!testingActive)
            return;

        float targetWidth = setToggleTo ? ExpandedWidth : collasedWidth;
        sideBar.sizeDelta = new Vector2(targetWidth, sideBar.sizeDelta.y);
    }

    private void OnToggleValueChanged(bool isOn)
    {
        if(isOn)
        {
            toggleButtonText.SetText("<");
        }
        else
        {
            toggleButtonText.SetText(">");
        }
        if (_animationRoutine != null)
        {
            StopCoroutine(_animationRoutine);
        }
        if (instantChange)
        {
            float targetWidth = isOn ? ExpandedWidth : collasedWidth;
            sideBar.sizeDelta = new Vector2(targetWidth, sideBar.sizeDelta.y);
        }
        else
        {
            _animationRoutine = StartCoroutine(AnimateSidebar(isOn));
        }
    }

    private IEnumerator AnimateSidebar(bool expand)
    {
        float elapsedTime = 0f;
        float startWidth = sideBar.sizeDelta.x;
        float targetWidth = expand ? ExpandedWidth : collasedWidth;
        while (elapsedTime < animationDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / animationDuration);
            float easedT = easingCurve.Evaluate(t);
            float newWidth = Mathf.Lerp(startWidth, targetWidth, easedT);
            _toggleButtonRect.anchoredPosition = new Vector2(newWidth, _toggleButtonRect.anchoredPosition.y);
            sideBar.sizeDelta = new Vector2(newWidth, sideBar.sizeDelta.y);
            yield return null;
        }
        sideBar.sizeDelta = new Vector2(targetWidth, sideBar.sizeDelta.y);
    }
}
