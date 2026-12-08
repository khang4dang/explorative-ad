using UnityEngine;
using UnityEngine.Video;  // This allows you to use the VideoPlayer class
using System.Collections;

public class StartScreenManager : MonoBehaviour
{
    [System.Serializable]
    public class ComponentEntry
    {
        public MonoBehaviour component;  // The component to enable
        public bool enableAfterPrevious;  // If true, this component will be enabled after the previous one finishes
        public float delayAfterPrevious;  // Delay in seconds before enabling if enableAfterPrevious is true
    }

    public GameObject startScreen;  // This could be either the Canvas or the Text GameObject
    public ComponentEntry[] componentsToEnable;  // Array of components with timing options
    public AudioSource startScreenAudioSource;   // Reference to AudioSource on the StartScreen


    void Start()
    {
        // Ensure the start screen is visible at the start
        if (startScreen != null)
        {
            startScreen.SetActive(true);  // Show the start screen (Canvas or Text)
        }

        // Disable all components initially
        foreach (ComponentEntry entry in componentsToEnable)
        {
            entry.component.enabled = false; // Disable MonoBehaviour scripts
        }

        // If AudioSource exists, configure its settings
        if (startScreenAudioSource != null)
        {
            startScreenAudioSource.Stop();  // Ensure audio doesn't play at the start
        }
    }

    void Update()
    {
        // Check for mouse click or touch input
        if (Input.GetMouseButtonDown(0) || Input.touchCount > 0)
        {
            // If a click or tap is detected, start the sequence
            StartCoroutine(StartGameSequence());
        }
    }

    IEnumerator StartGameSequence()
    {
        // Hide the start screen when the game begins
        if (startScreen != null)
        {
            startScreen.SetActive(false);  // Hide the Canvas or Text
        }

        // If an AudioSource exists, start playing the audio after user interaction
        if (startScreenAudioSource != null)
        {
            startScreenAudioSource.volume = 0.25f;  // Set initial volume
            startScreenAudioSource.Play();  // Start playing the audio
            Debug.Log("Audio started playing after screen click.");
        }

        // Enable the components in the specified order
        for (int i = 0; i < componentsToEnable.Length; i++)
        {
            ComponentEntry entry = componentsToEnable[i];

            // If this component should be enabled after the previous one
            if (i > 0 && entry.enableAfterPrevious)
            {
                yield return new WaitForSeconds(entry.delayAfterPrevious);  // Wait for the specified delay
            }

            // Enable the component (MonoBehaviour scripts)
            entry.component.enabled = true;

            // If the component is a VideoPlayer, start playing the video and adjust volume
            VideoPlayer videoPlayer = entry.component.GetComponent<VideoPlayer>();
            if (videoPlayer != null)
            {
                // Ensure the VideoPlayer is using an AudioSource
                videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;

                // Play the video
                videoPlayer.Play();

                // Adjust the volume through its linked AudioSource (if applicable)
                AudioSource videoAudioSource = videoPlayer.GetComponent<AudioSource>();
                if (videoAudioSource != null)
                {
                    videoAudioSource.volume = 0.5f;  // Set the volume to 70%
                    Debug.Log("Setting VideoPlayer AudioSource volume to 0.7");
                }
                else
                {
                    // If no AudioSource is found, check if the VideoPlayer handles audio directly
                    Debug.Log("No AudioSource linked, check if VideoPlayer handles audio directly.");
                }
            }

            // If the component is an AudioSource, start playing the audio
            AudioSource audioSource = entry.component.GetComponent<AudioSource>();
            if (audioSource != null && !audioSource.isPlaying)
            {
                audioSource.volume = 1f;  // Set volume to 50% (range 0.0 to 1.0)
                audioSource.Play();  // Play the audio if it is not already playing
            }

            Debug.Log("Enabled: " + entry.component.name);
        }

        Debug.Log("Game Started!");
    }
}