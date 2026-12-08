using UnityEngine;
using UnityEngine.Video;
using UnityEngine.SceneManagement;
using System.Runtime.InteropServices;  // Required for calling JS functions in WebGL

public class VideoEndHandler : MonoBehaviour
{
    public VideoPlayer videoPlayer;  // Reference to the VideoPlayer component
    public bool restartScene = true;  // Flag to determine whether to restart scene or quit/redirect
    public string webGLRedirectUrl = "";  // URL to redirect to for WebGL

    // Import the JavaScript functions from the .jslib file
    #if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void RedirectWebGL(string url);

    [DllImport("__Internal")]
    private static extern void CloseWebGL();

    [DllImport("__Internal")]
    private static extern void EnableGyroscope();
    #endif

    void Start()
    {
        // Ensure the VideoPlayer component is assigned
        if (videoPlayer == null)
        {
            videoPlayer = GetComponent<VideoPlayer>();
        }

        // Add a listener for when the video finishes
        videoPlayer.loopPointReached += OnVideoEnd;

        // Call the EnableGyroscope function to start receiving gyroscope data
        #if UNITY_WEBGL && !UNITY_EDITOR
        EnableGyroscope();
        #endif
    }

    // Change this method to public so that it can be called from other scripts
    public void OnVideoEnd(VideoPlayer vp)
    {
        Debug.Log("Video ended. Restarting experience or handling quit/redirect...");
        RestartExperience();
    }

    // Method to restart the experience by reloading the scene, redirecting in WebGL, or quitting the app
    void RestartExperience()
    {
        #if UNITY_WEBGL && !UNITY_EDITOR
        if (restartScene)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);  // Restart scene for WebGL
            if (!string.IsNullOrWhiteSpace(webGLRedirectUrl))
                RedirectWebGL(webGLRedirectUrl);
        }
        #else
        if (restartScene)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);  // Restart scene for other platforms
        }
        else
        {
            Application.Quit();  // Quit the application for standalone builds
        }
        #endif
    }
}