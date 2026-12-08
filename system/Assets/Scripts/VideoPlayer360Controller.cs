using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// Controls 360° video playback and camera orientation
/// </summary>
public class VideoPlayer360Controller : MonoBehaviour
{
    [Header("Video Settings")]
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private Camera viewCamera;
    [SerializeField] private string videoPath;
    
    private float theta = 0.0f; // Horizontal rotation (yaw)
    private float phi = 0.0f;   // Vertical rotation (pitch)

    // 1) Expose events & flags:
    public event Action VideoStarted;
    public event Action VideoPaused;
    public event Action VideoFinished;
    private bool _isFinished;
    
    private void Start()
    {
        // Initialize video player
        if (videoPlayer == null)
        {
            videoPlayer = GetComponent<VideoPlayer>();
            if (videoPlayer == null)
            {
                Debug.LogError("VideoPlayer component not found");
                return;
            }
        }
        
        // Initialize camera
        if (viewCamera == null)
        {
            viewCamera = Camera.main;
            if (viewCamera == null)
            {
                Debug.LogError("Camera not found");
                return;
            }
        }
        
        // Set video path
        if (!string.IsNullOrEmpty(videoPath))
        {
            videoPlayer.url = videoPath;
        }

        // Ensure the VideoPlayer doesn’t loop
        videoPlayer.isLooping = false;

        // Hook into built-in callbacks:
        videoPlayer.loopPointReached += vp => {
            _isFinished = true;
            VideoFinished?.Invoke();
        };
    }
    
    private void Update()
    {
        // Update camera orientation
        UpdateCameraOrientation();
    }
 
    /// <summary>
    /// Updates the camera orientation based on theta and phi values
    /// </summary>
    private void UpdateCameraOrientation()
    {
        // Convert spherical coordinates to Euler angles
        Quaternion rotation = Quaternion.Euler(phi * Mathf.Rad2Deg, theta * Mathf.Rad2Deg, 0);
        viewCamera.transform.rotation = rotation;
    }
    
    /// <summary>
    /// Rotates the camera horizontally (yaw)
    /// </summary>
    public void RotateHorizontal(float amount)
    {
        theta += amount;
        
        // Keep theta within [0, 2π]
        if (theta < 0)
        {
            theta += 2 * Mathf.PI;
        }
        else if (theta > 2 * Mathf.PI)
        {
            theta -= 2 * Mathf.PI;
        }
    }
    
    /// <summary>
    /// Rotates the camera vertically (pitch)
    /// </summary>
    public void RotateVertical(float amount)
    {
        phi += amount;
        
        // Clamp phi to prevent camera flipping
        phi = Mathf.Clamp(phi, -Mathf.PI / 2 + 0.1f, Mathf.PI / 2 - 0.1f);
    }
    
    /// <summary>
    /// Toggles video playback between pause and play
    /// </summary>
    public void TogglePause()
    {
        if (IsPaused())
            Play();
        else
            Pause();
    }

    
    /// <summary>
    /// Pauses video playback
    /// </summary>
    public void Pause()
    {
        if (videoPlayer.isPlaying)
        {
            videoPlayer.Pause();
            // only raise VideoPaused if the clip hasn’t already finished:
            if (!_isFinished)
                VideoPaused?.Invoke();
            Debug.Log("Video paused");
        }
    }

    public bool IsPaused()   => !videoPlayer.isPlaying && !_isFinished;
    public bool IsFinished() => _isFinished;

    /// <summary>
    /// Resumes video playback
    /// </summary>
    public void Play()
    {
        if (!videoPlayer.isPlaying && !_isFinished)
        {
            videoPlayer.Play();
            VideoStarted?.Invoke();
            Debug.Log("Video resumed");
        }
    }

    /// <summary>
    /// Sets the video path and loads the video
    /// </summary>
    public void SetVideoPath(string path)
    {
        videoPath = path;
        videoPlayer.url = path;
        videoPlayer.Prepare();
    }
    
    /// <summary>
    /// Gets the current camera orientation
    /// </summary>
    public (float theta, float phi) GetCameraOrientation()
    {
        return (theta, phi);
    }
}