using UnityEngine;
using UnityEngine.Video;

public class VideoTiming : MonoBehaviour
{
    public VideoPlayer videoPlayer;
    public double startTime = 0.0; // Start at 0 seconds
    public double endTime = 143.0;  // Stop at 143 seconds

    private bool hasStarted = false;
    private VideoEndHandler videoEndHandler;

    void Start()
    {
        // Wait until start time to play the video
        videoPlayer.time = startTime;
        videoPlayer.Pause();

        // Get reference to the VideoEndHandler component
        videoEndHandler = GetComponent<VideoEndHandler>();

        // Add an event listener for when the video reaches the end naturally
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached += OnVideoEnd;
        }
    }

    void Update()
    {
        // Start playing the video when it reaches the desired start time
        if (!hasStarted && videoPlayer.time >= startTime)
        {
            videoPlayer.Play();
            hasStarted = true;
        }

        // Manually stop the video at the specified endTime
        if (videoPlayer.time >= endTime)
        {
            videoPlayer.Stop();

            // Call the VideoEndHandler's OnVideoEnd method manually
            if (videoEndHandler != null)
            {
                videoEndHandler.OnVideoEnd(videoPlayer);
            }
        }
    }

    // This method is called when the video reaches the end naturally
    void OnVideoEnd(VideoPlayer vp)
    {
        if (videoEndHandler != null)
        {
            videoEndHandler.OnVideoEnd(vp);
        }
    }
}