using UnityEngine;
using System.Runtime.InteropServices;  // Required for calling JS functions

public class FullscreenButtonController : MonoBehaviour
{
    #if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern void FullScreenWebGL();
    #endif

    void Update()
    {
        // Check for mouse click or touch input
        #if UNITY_WEBGL && !UNITY_EDITOR
        if (Input.GetMouseButtonDown(0) || Input.touchCount > 0)
        {
            EnterFullscreen();  // Enter fullscreen mode on input
        }
        #endif
    }

    void EnterFullscreen()
    {
        // Check if the game is not already in fullscreen mode
        if (!Screen.fullScreen)
        {
            // For WebGL builds, call the JavaScript function
            #if UNITY_WEBGL && !UNITY_EDITOR
            FullScreenWebGL();  // Calls the JS function to go fullscreen
            #else
            // For other platforms, use Unity's fullscreen API
            Screen.fullScreen = true;
            #endif

            Debug.Log("Entering Fullscreen Mode");
        }
    }
}