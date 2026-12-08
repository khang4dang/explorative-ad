using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Records audio from the microphone and plays feedback prompts.
/// </summary>
public class AudioRecorder : MonoBehaviour
{

    [Header("Auto-Stop on Silence")]
    [SerializeField, Range(0.1f, 1f)]
    private float silenceFactor = 0.6f;    // silence = RMS < peakRms * silenceFactor
    [SerializeField] private float silenceTimeout = 1.5f;        // seconds of continuous silence before stopping

    [Header("Recording Settings")]
    [SerializeField] private float maxRecordingTime = 10f;
    [SerializeField] private int recordingFrequency = 48000;
    [SerializeField] private string microphoneDeviceName = null; // Default device

    private float _silenceTimer = 0f;
    private int   _prevMicPos = 0;
    // remember the loudest RMS so far
    private float peakRms = 0f;

    private void Update()
    {
        // if we’re recording, check for silence
        if (isRecording && recordedClip != null)
        {
            int micPos = Microphone.GetPosition(microphoneDeviceName);
            int diff = micPos - _prevMicPos;
            if (diff > 0)
            {
                float[] samples = new float[diff * recordedClip.channels];
                recordedClip.GetData(samples, _prevMicPos);

                // compute RMS
                float sum = 0f;
                foreach (var s in samples) sum += s * s;
                float rms = Mathf.Sqrt(sum / samples.Length);
                // update running peak
                if (rms > peakRms)
                    peakRms = rms;

                // dynamic threshold at 50% of that peak
                float dynThresh = peakRms * silenceFactor;

                if (rms < dynThresh)
                    _silenceTimer += Time.deltaTime;
                else
                    _silenceTimer = 0f;

                if (_silenceTimer >= silenceTimeout)
                {
                    Debug.Log("Silence detected, stopping recording");
                    StopRecording();
                }
            }

            _prevMicPos = micPos;
        }
    }

    
    // We no longer require you to drag in an AudioSource; it will be grabbed in Awake()
    private AudioSource feedbackAudioSource;
    
    [Header("Audio Feedback (drag these once)")]
    [SerializeField] private AudioClip listeningPrompt;
    [SerializeField] private AudioClip followUpPrompt;
    [SerializeField] private AudioClip playbackPrompt;
    
    private AudioClip recordedClip;
    private bool isRecording = false;

    private void Awake()
    {
       // Force-create a dedicated AudioSource for prompts
       feedbackAudioSource = gameObject.AddComponent<AudioSource>();
       feedbackAudioSource.playOnAwake = false;
    }
    
    /// <summary>
    /// Starts recording audio from the microphone.
    /// </summary>
    public void StartRecording()
    {
        if (isRecording) StopRecording();
        
        if (Microphone.devices.Length == 0)
        {
            Debug.LogError("No microphone device found");
            return;
        }
        
        if (string.IsNullOrEmpty(microphoneDeviceName))
            microphoneDeviceName = Microphone.devices[0];
        
        recordedClip = Microphone.Start(microphoneDeviceName, false, Mathf.CeilToInt(maxRecordingTime), recordingFrequency);
        isRecording = true;
        _silenceTimer = 0f;
        _prevMicPos = 0;
        peakRms = 0f;              // reset dynamic peak at start
        Debug.Log($"Started recording from {microphoneDeviceName}");
    }
    
    /// <summary>
    /// Stops recording and trims the clip.
    /// </summary>
    public void StopRecording()
    {
        if (!isRecording) return;
        
        int position = Microphone.GetPosition(microphoneDeviceName);
        Microphone.End(microphoneDeviceName);
        isRecording = false;
        
        if (position <= 0 || recordedClip == null)
        {
            Debug.LogWarning("No audio was recorded");
            recordedClip = null;
            return;
        }
        
        // Trim the clip to the actual recorded length
        AudioClip newClip = AudioClip.Create(recordedClip.name, position, recordedClip.channels, recordedClip.frequency, false);
        float[] samples = new float[position * recordedClip.channels];
        recordedClip.GetData(samples, 0);
        newClip.SetData(samples, 0);
        recordedClip = newClip;
        
        Debug.Log($"Stopped recording. Clip length: {recordedClip.length:0.00}s");
    }

    /// <summary>
    /// Returns true if the mic is currently recording.
    /// </summary>
    public bool IsRecording()
    {
        return isRecording;
    }

    /// <summary>
    /// Returns the recorded AudioClip.
    /// </summary>
    public AudioClip GetRecordedClip() => recordedClip;
    
    /// <summary>
    /// Returns the recorded clip as WAV bytes.
    /// </summary>
    public byte[] GetWavBytes()
    {
        if (recordedClip == null)
        {
            Debug.LogError("No recorded clip available");
            return null;
        }
        
        float[] samples = new float[recordedClip.samples * recordedClip.channels];
        recordedClip.GetData(samples, 0);
        return ConvertAudioClipToWav(recordedClip, samples);
    }

    /// <summary>
    /// Saves the most recent recording to disk as a WAV.
    /// </summary>
    public string SaveRecordingToFile(string baseFilename = "user_recording")
    {
        if (recordedClip == null)
        {
            Debug.LogWarning("No recorded clip to save");
            return null;
        }

        // Make a folder for user audio
        string folder = Path.Combine(Application.persistentDataPath, "UserAudio");
        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);

        // Timestamp and filename
        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string filename = $"{timestamp}_{baseFilename}.wav";
        string path = Path.Combine(folder, filename);

        // Get the raw samples and convert to WAV
        float[] samples = new float[recordedClip.samples * recordedClip.channels];
        recordedClip.GetData(samples, 0);
        byte[] wavBytes = ConvertAudioClipToWav(recordedClip, samples);

        // Write the full WAV (header + samples) to disk
        File.WriteAllBytes(path, wavBytes);

        Debug.Log($"User recording saved to: {path}");
        return path;
    }
    
    /// <summary>
    /// Plays one of the feedback prompts.
    /// </summary>
    public void PlayFeedbackPrompt(FeedbackPromptType promptType)
    {
        AudioClip clipToPlay = promptType switch
        {
            FeedbackPromptType.Listening => listeningPrompt,
            FeedbackPromptType.FollowUp  => followUpPrompt,
            FeedbackPromptType.Playback  => playbackPrompt,
            _ => null
        };
        
        if (clipToPlay == null)
        {
            Debug.LogWarning($"[AudioRecorder] No clip assigned for {promptType}");
            return;
        }
        
        // ← use PlayOneShot to guarantee it actually fires  
        feedbackAudioSource.PlayOneShot(clipToPlay);
    }
    
    /// <summary>
    /// Plays any AudioClip through the feedback AudioSource.
    /// </summary>
    public void PlayAudioClip(AudioClip clip)
    {
        if (clip == null)
        {
            Debug.LogWarning("Attempted to play a null clip");
            return;
        }
        feedbackAudioSource.PlayOneShot(clip);
    }
    
    /// <summary>
    /// Provides external access to the internal AudioSource.
    /// </summary>
    public AudioSource GetFeedbackSource() 
    {
        return feedbackAudioSource;
    }

    /// <summary>
    /// Converts an AudioClip to WAV format.
    /// </summary>
    private byte[] ConvertAudioClipToWav(AudioClip clip, float[] samples)
    {
        using (var stream = new MemoryStream())
        using (var writer = new BinaryWriter(stream))
        {
            // RIFF header
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + samples.Length * 2);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            // fmt chunk
            writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((ushort)1);
            writer.Write((ushort)clip.channels);
            writer.Write(clip.frequency);
            writer.Write(clip.frequency * clip.channels * 2);
            writer.Write((ushort)(clip.channels * 2));
            writer.Write((ushort)16);
            // data chunk
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(samples.Length * 2);
            // samples
            short maxVal = short.MaxValue;
            foreach (var f in samples)
                writer.Write((short)(Mathf.Clamp01(f) * maxVal));
            
            return stream.ToArray();
        }
    }
}

public enum FeedbackPromptType
{
    Listening,
    FollowUp,
    Playback
}

