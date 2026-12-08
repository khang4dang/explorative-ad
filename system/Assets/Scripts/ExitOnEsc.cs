using UnityEngine;

public class ExitOnEsc : MonoBehaviour
{
    void Update()
    {
        // Check if the ESC key is pressed
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            // Log a message for confirmation (optional)
            Debug.Log("ESC key pressed, quitting application.");

            // Quit the application
            Application.Quit();

            // If testing in the Unity Editor, stop the play mode
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #endif
        }
    }
}
