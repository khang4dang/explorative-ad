using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Captures the current view from the camera
/// </summary>
public class ImageCaptureService : MonoBehaviour
{
    [Header("Capture Settings")]
    [SerializeField] private Camera targetCamera;
    [SerializeField] private int captureWidth = 1920;
    [SerializeField] private int captureHeight = 1080;
    [SerializeField] private string captureDirectory = "CapturedImages";
    
    private void Start()
    {
        // Initialize camera reference if not set
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
            if (targetCamera == null)
            {
                Debug.LogError("Camera not found");
            }
        }
        
        // Create capture directory if it doesn't exist
        string fullPath = Path.Combine(Application.persistentDataPath, captureDirectory);
        if (!Directory.Exists(fullPath))
        {
            Directory.CreateDirectory(fullPath);
        }
    }
    
    /// <summary>
    /// Captures the current view from the camera as a Texture2D
    /// </summary>
    public Texture2D CaptureView()
    {
        if (targetCamera == null)
        {
            Debug.LogError("Target camera not assigned");
            return null;
        }
        
        // Create render texture
        RenderTexture renderTexture = new RenderTexture(captureWidth, captureHeight, 24);
        
        // Store current render texture
        RenderTexture currentRT = targetCamera.targetTexture;
        
        // Set camera to render to our render texture
        targetCamera.targetTexture = renderTexture;
        targetCamera.Render();
        
        // Create texture to hold the captured image
        Texture2D capturedTexture = new Texture2D(captureWidth, captureHeight, TextureFormat.RGB24, false);
        
        // Read pixels from render texture
        RenderTexture.active = renderTexture;
        capturedTexture.ReadPixels(new Rect(0, 0, captureWidth, captureHeight), 0, 0);
        capturedTexture.Apply();
        
        // Restore camera settings
        targetCamera.targetTexture = currentRT;
        RenderTexture.active = null;
        
        // Clean up
        Destroy(renderTexture);
        
        return capturedTexture;
    }
    
    /// <summary>
    /// Captures the current view and returns it as a PNG byte array
    /// </summary>
    public byte[] CaptureViewAsPNG()
    {
        Texture2D texture = CaptureView();
        if (texture == null)
        {
            return null;
        }
        
        byte[] bytes = texture.EncodeToPNG();
        Destroy(texture);
        
        return bytes;
    }
    
    /// <summary>
    /// Captures the current view and returns it as a Base64 string
    /// </summary>
    public string CaptureViewAsBase64()
    {
        byte[] bytes = CaptureViewAsPNG();
        if (bytes == null)
        {
            return null;
        }
        
        return Convert.ToBase64String(bytes);
    }
    
    /// <summary>
    /// Captures the current view and saves it to a file
    /// </summary>
    public string SaveCaptureToFile(string baseFilename = "capture")
    {
        byte[] bytes = CaptureViewAsPNG();
        if (bytes == null)
        {
            return null;
        }
        
        // Create timestamped filename
        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string filename = $"{timestamp}_{baseFilename}.png";
        
        // Save to file
        string fullPath = Path.Combine(Application.persistentDataPath, captureDirectory, filename);
        File.WriteAllBytes(fullPath, bytes);

        Debug.Log("PersistentDataPath is: " + Application.persistentDataPath);
        Debug.Log($"Captured view saved to {fullPath}");
        
        return fullPath;
    }
    
    /// <summary>
    /// Sets the target camera for capturing
    /// </summary>
    public void SetTargetCamera(Camera camera)
    {
        targetCamera = camera;
    }
    
    /// <summary>
    /// Sets the capture resolution
    /// </summary>
    public void SetCaptureResolution(int width, int height)
    {
        captureWidth = width;
        captureHeight = height;
    }

}