using UnityEngine;
using UnityEngine.InputSystem;

public class CameraOrbit : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform targetObject;

    [Header("Orbit Settings")]
    [SerializeField] private float orbitDistance = 10f;
    [SerializeField] private float orbitSpeed = 30f;
    [SerializeField] private float verticalAngle = 30f;

    [Header("Input")]
    [SerializeField] private bool useMouseInput = false;
    [SerializeField] private float mouseSensitivity = 2f;

    [Header("Scroll Wheel")]
    [SerializeField] private float scrollSensitivity = 2f;
    [SerializeField] private float minDistance = 2f;
    [SerializeField] private float maxDistance = 50f;

    [Header("Debug")]
    [SerializeField] private bool debugMode = false;

    private float currentHorizontalAngle = 0f;
    private float currentVerticalAngle;

    private void Start()
    {
        if (targetObject == null)
        {
            Debug.LogWarning("CameraOrbit: No target object assigned!");
            return;
        }

        currentVerticalAngle = verticalAngle;
    }

    private void LateUpdate()
    {
        if (targetObject == null)
        {
            if (debugMode)
                Debug.LogWarning("CameraOrbit: Target object is null!");
            return;
        }

        if (useMouseInput)
        {
            HandleMouseInput();
        }
        else
        {
            HandleAutoRotation();
        }

        HandleScrollWheel();
        UpdateCameraPosition();
    }

    private void HandleAutoRotation()
    {
        currentHorizontalAngle += orbitSpeed * Time.deltaTime;
        if (currentHorizontalAngle >= 360f)
            currentHorizontalAngle -= 360f;
    }

    private void HandleMouseInput()
    {
        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        bool rightMousePressed = Mouse.current.rightButton.isPressed;

        if (debugMode)
        {
            Debug.Log($"Mouse Input - Delta: {mouseDelta}, Right Button Pressed: {rightMousePressed}");
        }

        if (rightMousePressed)
        {
            currentHorizontalAngle += mouseDelta.x * mouseSensitivity * 0.1f;
            currentVerticalAngle -= mouseDelta.y * mouseSensitivity * 0.1f;
            currentVerticalAngle = Mathf.Clamp(currentVerticalAngle, -80f, 80f);

            if (debugMode)
            {
                Debug.Log($"Camera Updated - H: {currentHorizontalAngle}, V: {currentVerticalAngle}");
            }
        }
    }

    private void HandleScrollWheel()
    {
        float scrollDelta = Mouse.current.scroll.ReadValue().y;

        if (Mathf.Abs(scrollDelta) > 0.01f)
        {
            orbitDistance -= scrollDelta * scrollSensitivity * 0.01f;
            orbitDistance = Mathf.Clamp(orbitDistance, minDistance, maxDistance);

            if (debugMode)
            {
                Debug.Log($"Scroll Wheel - New Distance: {orbitDistance}");
            }
        }
    }

    private void UpdateCameraPosition()
    {
        float horizontalRadians = currentHorizontalAngle * Mathf.Deg2Rad;
        float verticalRadians = currentVerticalAngle * Mathf.Deg2Rad;

        float horizontalDistance = orbitDistance * Mathf.Cos(verticalRadians);
        float verticalOffset = orbitDistance * Mathf.Sin(verticalRadians);

        Vector3 offset = new Vector3(
            Mathf.Sin(horizontalRadians) * horizontalDistance,
            verticalOffset,
            Mathf.Cos(horizontalRadians) * horizontalDistance
        );

        transform.position = targetObject.position + offset;
        transform.LookAt(targetObject.position);
    }
}