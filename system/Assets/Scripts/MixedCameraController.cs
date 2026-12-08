using UnityEngine;

public class MixedCameraController : MonoBehaviour
{
    private Quaternion gyroInitialRotation;
    private Vector2 lastTouchPosition;
    private float dragSensitivity = 0.1f;

    void Start()
    {
        if (SystemInfo.supportsGyroscope)
        {
            Input.gyro.enabled = true;
            gyroInitialRotation = Quaternion.Euler(90f, 0f, 0f);
        }
    }

    void Update()
    {
        // Check for touch input
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Moved)
            {
                // Handle touch input
                Vector2 delta = touch.deltaPosition;
                float rotationX = delta.x * dragSensitivity;
                float rotationY = -delta.y * dragSensitivity;

                transform.Rotate(Vector3.up, rotationX, Space.World);
                transform.Rotate(Vector3.right, rotationY, Space.Self);
            }
        }
        else
        {
            // If no touch input, apply gyroscope
            ApplyGyroscope();
        }
    }

    private void ApplyGyroscope()
    {
        Quaternion gyroRotation = Input.gyro.attitude;
        transform.localRotation = gyroInitialRotation * gyroRotation;
    }
}