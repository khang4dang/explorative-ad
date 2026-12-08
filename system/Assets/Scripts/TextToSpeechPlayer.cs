using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json; 

public class TextToSpeechPlayer : MonoBehaviour
{
    [Header("Core Components")]
    [SerializeField] private OpenAIService openAIService;

    [Header("OpenAI Settings")]
    [SerializeField] private string voice = "alloy";
    private const int SampleRate = 24000;
    [SerializeField] private int maxDurationSeconds = 600;

    // computed in Awake...
    private int maxQueueSize;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip   processingCue;

    // ⬇️ ADD NEW FIELD *HERE*, AFTER the existing serialized ones
    [SerializeField] private string ttsInstructions = "Speak in a professional and positive tone.";

    
    // low-latency feeding queue + full capture buffer
    private Queue<float>  sampleQueue = new Queue<float>();
    private List<float>   fullBuffer  = new List<float>();

    private bool         isStreaming = false;

    private const string endpoint = "https://api.openai.com/v1/audio/speech";
    private AudioClip streamingClip;
    private bool     clipInitialized = false;

    // Add public setters:
    public void SetVoice(string v) { if (!string.IsNullOrEmpty(v)) voice = v; }
    public void SetInstructions(string s) { if (!string.IsNullOrEmpty(s)) ttsInstructions = s; }


    void Awake()
    {
        // set the absolute max samples we'll ever buffer
        maxQueueSize = SampleRate * maxDurationSeconds;

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        if (openAIService == null)
            openAIService = FindObjectOfType<OpenAIService>();
        if (openAIService == null)
            Debug.LogError("[TTS] OpenAIService not found!");
    }
    public event Action PlaybackFinished;

    public IEnumerator SpeakAndWait(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || isStreaming)
            yield break;

        // mark that we’re in flight
        isStreaming = true;
        clipInitialized = false;
        sampleQueue.Clear();

        // 1) processing cue…
        if (processingCue != null)
            audioSource.PlayOneShot(processingCue);
        yield return new WaitWhile(() => audioSource.isPlaying);

        // 2) streaming clip…
        int sampleRate = 24000;
        int maxSamples = sampleRate * maxDurationSeconds;

        var clip = AudioClip.Create("TTS_Stream", maxSamples, 1, sampleRate, /*stream*/ true, OnAudioRead, null);
        audioSource.clip = clip;
        audioSource.loop = false;
        audioSource.Play();

       // 3) run the HTTP stream to enqueue PCM
        yield return StartCoroutine(StreamTts(text));

        // 4) tell us “no more bytes coming”
        isStreaming = false;

        // wait until queue is empty
        yield return new WaitUntil(() => !isStreaming && sampleQueue.Count == 0);

        yield return new WaitForSeconds(1f);

        // 5) stop the streaming clip (so no trailing silence)
        audioSource.Stop();
        Debug.Log("[TTS] Playback finished");
        PlaybackFinished?.Invoke();
        // --- save AI response as WAV ---
        SaveFullBufferAsWav("ai_response");
    }

    private void OnAudioRead(float[] data)
    {
        for (int i = 0; i < data.Length; i++)
            data[i] = sampleQueue.Count > 0
                ? sampleQueue.Dequeue()
                : 0f;
    }
    
    /// <summary>
    /// Call this for each little snippet (delta) as it arrives.
    /// </summary>
    public void StreamSpeak(string textDelta)
    {
        if (string.IsNullOrWhiteSpace(textDelta)) return;

        // 1) On first ever snippet, create the streaming clip:
        if (!clipInitialized)
        {
            sampleQueue.Clear();
            streamingClip = AudioClip.Create(
                name: "TTS_Stream",
                lengthSamples: maxQueueSize,       // total capacity
                channels: 1,
                frequency: SampleRate,
                stream: true,
                pcmreadercallback: OnAudioRead,
                pcmsetpositioncallback: null
            );
            audioSource.clip = streamingClip;
            clipInitialized = true;
        }

        // 2) If the clip isn’t playing yet, start it:
        if (!audioSource.isPlaying)
        {
            audioSource.loop = true;
            audioSource.Play();
            Debug.Log("[TTS] Streaming playback started.");
        }

        // 3) Fire off a small TTS stream for *this* snippet:
        StartCoroutine(StreamTts(textDelta));
    }


    private IEnumerator StreamTts(string text)
    {
        if (openAIService == null)
            yield break;

        var apiKey = openAIService.ApiKey;
        if (string.IsNullOrEmpty(apiKey))
        {
            Debug.LogError("[TTS] missing API key");
            yield break;
        }

        // build payload
        var payload = new
        {
            model = "gpt-4o-mini-tts",   // per your request: keep TTS model unchanged
            voice = voice,
            input = text,
            instructions = ttsInstructions,
            response_format = "pcm",
            stream = true
        };

        var body = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(payload));

        using var uwr = new UnityWebRequest(endpoint, "POST") {
            uploadHandler   = new UploadHandlerRaw(body) { contentType = "application/json" },
            downloadHandler = new StreamingDownloadHandler(OnBytesReceived),
            timeout         = 60
        };
        uwr.SetRequestHeader("Authorization", $"Bearer {openAIService.ApiKey}");

        yield return uwr.SendWebRequest();
        if (uwr.result != UnityWebRequest.Result.Success)
            Debug.LogError($"TTS chunk fail: {uwr.error}");

    }

    private void OnBytesReceived(byte[] bytes)
    {
        int limit = bytes.Length - (bytes.Length % 2);
        for (int i = 0; i < limit; i += 2)
        {
            short s = (short)(bytes[i] | (bytes[i + 1] << 8));
            float f = s / 32768f;
            // only enqueue if we haven't filled the clip
            if (sampleQueue.Count < maxQueueSize)
            {
                sampleQueue.Enqueue(f);
                fullBuffer.Add(f);
            }
            else
            {
                Debug.LogWarning("[TTS] sample queue full – dropping frame");
            }
        }

        if (!audioSource.isPlaying)
        {
            audioSource.Play();
            Debug.Log("[TTS] got first PCM chunk, starting playback");
        }
    }

    private class StreamingDownloadHandler : DownloadHandlerScript
    {
        private readonly Action<byte[]> onData;
        public StreamingDownloadHandler(Action<byte[]> onData)
            : base(new byte[1 << 16])
        {
            this.onData = onData;
        }

        protected override bool ReceiveData(byte[] data, int dataLength)
        {
            if (dataLength > 0)
            {
                var chunk = new byte[dataLength];
                Array.Copy(data, 0, chunk, 0, dataLength);
                onData?.Invoke(chunk);
            }
            return true;
        }
    }

    /// <summary>
    /// Takes the full float-buffered PCM samples and writes a standard 16-bit WAV file.
    /// </summary>
    private void SaveFullBufferAsWav(string baseFilename)
    {
        if (fullBuffer == null || fullBuffer.Count == 0)
        {
            Debug.LogWarning("[TTS] No audio in fullBuffer to save.");
            return;
        }

        // Prepare folder
        string folder = Path.Combine(Application.persistentDataPath, "AIAudio");
        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);

        // Timestamped filename
        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string filename  = $"{timestamp}_{baseFilename}.wav";
        string path      = Path.Combine(folder, filename);

        // Convert floats to 16-bit PCM
        var byteStream = new MemoryStream();
        using (var writer = new BinaryWriter(byteStream))
        {
            int sampleCount = fullBuffer.Count;
            int channels    = 1;
            int sampleRate  = SampleRate;
            int byteRate    = sampleRate * channels * 2;

            // --- RIFF header ---
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + sampleCount * 2);                  // file size minus 8
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));

            // --- fmt chunk ---
            writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);                                    // subchunk1 size
            writer.Write((ushort)1);                             // PCM format
            writer.Write((ushort)channels);
            writer.Write(sampleRate);
            writer.Write(byteRate);
            writer.Write((ushort)(channels * 2));                // block align
            writer.Write((ushort)16);                            // bits per sample

            // --- data chunk ---
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(sampleCount * 2);

            // Write PCM samples (little-endian 16-bit)
            foreach (var f in fullBuffer)
            {
                short s = (short)(Mathf.Clamp01(f) * short.MaxValue);
                writer.Write(s);
            }
        }

        // Save to disk
        try
        {
            File.WriteAllBytes(path, byteStream.ToArray());
            Debug.Log($"AI TTS saved to WAV at: {path}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to save AI TTS WAV: {e.Message}");
        }
    }

}
