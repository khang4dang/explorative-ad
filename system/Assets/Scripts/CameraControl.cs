using UnityEngine;

public class CameraController : MonoBehaviour
{
    public float rotationSpeed = 100.0f; // Speed for rotation
    private Vector2 touchStart; // To track touch/mouse starting position

    private bool isDragging = false; // To track mouse dragging state
    private Vector2 lastMousePosition; // To store the last mouse position for dragging

    void Update()
    {
        // Handle keyboard input for desktop
        HandleKeyboardInput();

        // Handle touch input for mobile
        HandleTouchInput();

        // Handle mouse drag input for desktop
        HandleMouseInput();
    }

    // Handle keyboard input (arrow keys or WASD)
    void HandleKeyboardInput()
    {
        float horizontalInput = Input.GetAxis("Horizontal"); // A/D or Left/Right Arrow
        float verticalInput = Input.GetAxis("Vertical"); // W/S or Up/Down Arrow

        // Rotate camera based on keyboard input
        transform.Rotate(Vector3.up, horizontalInput * rotationSpeed * Time.deltaTime);
        transform.Rotate(Vector3.left, verticalInput * rotationSpeed * Time.deltaTime);
    }

    // Handle touch input for mobile devices
    void HandleTouchInput()
    {
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);

            if (touch.phase == TouchPhase.Began)
            {
                touchStart = touch.position;
            }
            else if (touch.phase == TouchPhase.Moved)
            {
                // Calculate touch movement and rotate camera accordingly
                Vector2 touchDelta = touch.position - touchStart;
                transform.Rotate(Vector3.up, touchDelta.x * rotationSpeed * Time.deltaTime / Screen.width);
                transform.Rotate(Vector3.left, -touchDelta.y * rotationSpeed * Time.deltaTime / Screen.height);

                // Update touch start position
                touchStart = touch.position;
            }
        }
    }

    // Handle mouse drag input for desktop
    void HandleMouseInput()
    {
        if (Input.GetMouseButtonDown(0)) // Left mouse button pressed
        {
            isDragging = true;
            lastMousePosition = Input.mousePosition;
        }

        if (Input.GetMouseButtonUp(0)) // Left mouse button released
        {
            isDragging = false;
        }

        if (isDragging)
        {
            Vector2 currentMousePosition = Input.mousePosition;
            Vector2 mouseDelta = currentMousePosition - lastMousePosition;

            // Rotate camera based on mouse drag movement
            transform.Rotate(Vector3.up, mouseDelta.x * rotationSpeed * Time.deltaTime / Screen.width);
            transform.Rotate(Vector3.left, -mouseDelta.y * rotationSpeed * Time.deltaTime / Screen.height);

            // Update the last mouse position
            lastMousePosition = currentMousePosition;
        }
    }
}
