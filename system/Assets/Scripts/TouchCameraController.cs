using UnityEngine;

public class TouchCameraController : MonoBehaviour
{
    private Vector2 lastTouchPosition;
    private float dragSensitivity = 0.1f;  // Adjust this to change drag speed
    private float verticalRotationLimit = 0.5f;  // Limit for up/down movement
    private float currentVerticalRotation = 0f;  // Track current vertical rotation

    void Update()
    {
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Moved)
            {
                Vector2 delta = touch.deltaPosition;
                float rotationX = delta.x * dragSensitivity;
                float rotationY = -delta.y * dragSensitivity;  // Invert Y for natural feel

                // Rotate camera horizontally (left/right) based on touch movement
                transform.Rotate(Vector3.up, rotationX, Space.World);  // Horizontal rotation

                // Clamp the vertical rotation (up/down) within the limit
                currentVerticalRotation += rotationY;
                currentVerticalRotation = Mathf.Clamp(currentVerticalRotation, -verticalRotationLimit, verticalRotationLimit);

                // Apply the limited vertical rotation
                transform.localEulerAngles = new Vector3(currentVerticalRotation, transform.localEulerAngles.y, 0);
            }
        }
    }
}
