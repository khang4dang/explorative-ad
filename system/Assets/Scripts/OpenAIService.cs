using System;
using System.Collections.Generic;
using System.IO;
using System.Collections;  
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using OpenAIModels;
using Newtonsoft.Json;

public class OpenAIService : MonoBehaviour
{
    [Header("API Configuration")]
    private string apiKey;

    private void Awake()
    {
        apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")?.Trim();
        if (string.IsNullOrEmpty(apiKey))
        {
            string path = Path.Combine(Application.persistentDataPath, "openai-api-key.txt");
            try
            {
                if (File.Exists(path))
                    apiKey = File.ReadAllText(path).Trim();
            }
            catch (IOException)
            {
                Debug.LogError("Could not read the local OpenAI credential file.");
            }
            catch (UnauthorizedAccessException)
            {
                Debug.LogError("Access denied to the local OpenAI credential file.");
            }
        }
        if (string.IsNullOrEmpty(apiKey))
            Debug.LogWarning("OpenAI credentials are missing. See the system README before starting an inquiry.");
    }
    public string ApiKey => apiKey;
    [SerializeField] private string modelName = "gpt-5-mini";
    
    [Header("API Endpoints")]
    [SerializeField] private string chatCompletionEndpoint = "https://api.openai.com/v1/chat/completions";
    [SerializeField] private string audioTranscriptionEndpoint = "https://api.openai.com/v1/audio/transcriptions";
    [SerializeField] private string textToSpeechEndpoint = "https://api.openai.com/v1/audio/speech";

    [Serializable]
    public class StreamingChoice
    {
        public Delta delta;
    }
    [Serializable]
    public class Delta
    {
        public string content;
    }
    [Serializable]
    public class ChatCompletionStreamResponse
    {
        public List<StreamingChoice> choices;
    }

    
    /// <summary>
    /// Sends an image and question to OpenAI for description.
    /// </summary>
    public async Task<string> DescribeImage(string base64Image, string question, List<ChatMessage> conversationHistory)
    {
        try
        {
            // Create a system message.
            ChatMessage systemMessage = new ChatMessage(
                "system",
                "You're an experienced and professional audio describer. Provide accurate and concise descriptions of the scene based on what was asked and what is in the scene only. " +
                "When you describe characters/humans, make sure to include physical appearance (e.g. costumes, facial expression) " +
                "and also the race. Don't summarize or give conclusion in the end. Don't mention image (use scene instead). " +
                "Just provide factual information, what you see, don't interpret the visual information or give your opinion." +
                "Your answer should be less than 30 words."
            );
            
            // Create a list of message content parts for the user message.
            List<MessageContent> contentParts = new List<MessageContent>
            {
                MessageContent.CreateTextContent(question),
                MessageContent.CreateImageContent(base64Image)
            };
            
            // Create the user message using the content list.
            ChatMessage userMessage = new ChatMessage("user", contentParts);
            
            // Build the messages list.
            List<ChatMessage> messages = new List<ChatMessage> { systemMessage, userMessage };
            if (conversationHistory != null && conversationHistory.Count > 0)
            {
                messages.AddRange(conversationHistory);
            }
            
            // Create the request.
            ChatCompletionRequest requestData = new ChatCompletionRequest
            {
                model = modelName,
                messages = messages,
                temperature = 0.7f,
                max_tokens = 16384
            };
            
            // Serialize the request to JSON using Newtonsoft.Json.
            string jsonRequest = JsonConvert.SerializeObject(requestData);
            Debug.Log("Request JSON: " + jsonRequest);
            
            // Prepare the UnityWebRequest.
            using (UnityWebRequest webRequest = new UnityWebRequest(chatCompletionEndpoint, "POST"))
            {
                byte[] jsonToSend = Encoding.UTF8.GetBytes(jsonRequest);
                webRequest.uploadHandler = new UploadHandlerRaw(jsonToSend);
                webRequest.downloadHandler = new DownloadHandlerBuffer();
                webRequest.SetRequestHeader("Content-Type", "application/json");
                webRequest.SetRequestHeader("Authorization", $"Bearer {apiKey}");
                
                // Send and await response.
                await AwaitWebRequest(webRequest);
                
                if (webRequest.result == UnityWebRequest.Result.ConnectionError ||
                    webRequest.result == UnityWebRequest.Result.ProtocolError)
                {
                    Debug.LogError($"Error: {webRequest.error}");
                    return $"Error obtaining description: {webRequest.error}";
                }
                else
                {
                    // Get raw JSON.
                    string jsonResponse = webRequest.downloadHandler.text;
                    Debug.Log("Raw AI Response JSON: " + jsonResponse);
                    
                    // Deserialize the response.
                    ChatCompletionResponse response = JsonConvert.DeserializeObject<ChatCompletionResponse>(jsonResponse);
                    if (response.choices != null && response.choices.Count > 0)
                    {
                        // Convert the content to string.
                        string aiContent = Convert.ToString(response.choices[0].message.content);
                        Debug.Log("Parsed AI Response: " + aiContent);
                        return aiContent;
                    }
                    else
                    {
                        Debug.Log("Error: No response from AI");
                        return "Error: No response from AI";
                    }
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Exception in DescribeImage: {e.Message}");
            return $"Error obtaining description: {e.Message}";
        }
    }
    
    /// <summary>
    /// Transcribes audio using OpenAI's Whisper API.
    /// </summary>
    public async Task<string> TranscribeAudio(byte[] audioData)
    {
        try
        {
            WWWForm form = new WWWForm();
            form.AddBinaryData("file", audioData, "audio.wav", "audio/wav");
            form.AddField("model", "gpt-4o-transcribe");
            form.AddField("language", "en");
            
            using (UnityWebRequest webRequest = UnityWebRequest.Post(audioTranscriptionEndpoint, form))
            {
                webRequest.SetRequestHeader("Authorization", $"Bearer {apiKey}");
                await AwaitWebRequest(webRequest);
                
                if (webRequest.result == UnityWebRequest.Result.ConnectionError ||
                    webRequest.result == UnityWebRequest.Result.ProtocolError)
                {
                    Debug.LogError($"Error: {webRequest.error}");
                    return "";
                }
                else
                {
                    string jsonResponse = webRequest.downloadHandler.text;
                    AudioTranscriptionResponse response = JsonConvert.DeserializeObject<AudioTranscriptionResponse>(jsonResponse);
                    return response.text.Trim();
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Exception in TranscribeAudio: {e.Message}");
            return "";
        }
    }
    
    /// <summary>
    /// Streams a TTS request back as an AudioClip (playable immediately)
    /// and writes the raw MP3 bytes to disk once complete.
    /// </summary>
    /// <summary>
    /// Streams the TTS response back as an AudioClip (so we can begin playback
    /// immediately) and at the same time writes the raw MP3 bytes to disk.
    /// </summary>
    public IEnumerator TextToSpeechStreamAndSave(string text, Action<AudioClip> onClipReady)
    {
        // Build the JSON body
        var req = new TextToSpeechRequest {
            model = "gpt-4o-mini-tts",
            voice = "sage",
            speed = 1.0f,
            input = text,
            instructions    = "Speak in a professional and positive tone.",
            response_format = "pcm"
        };
        string json = JsonConvert.SerializeObject(req);
        byte[] body = Encoding.UTF8.GetBytes(json);

        // set up the custom handler
        var handler = new StreamingDownloadHandler();
        
        // Create the UWR and apply timeout
        var uwr = new UnityWebRequest(textToSpeechEndpoint, "POST")
        {
            uploadHandler   = new UploadHandlerRaw(body),
            downloadHandler = handler
        };
        uwr.SetRequestHeader("Content-Type",  "application/json");
        uwr.SetRequestHeader("Authorization", $"Bearer {apiKey}");
        uwr.timeout = 600;

        // Prepare your streaming AudioClip
        const int sampleRate = 24000;    // match OpenAI's default PCM rate
        const int channels   = 1;
        int maxSamples = sampleRate * 10; // say a max of 10 seconds 

        // thread-safe queue of floats
        var sampleQueue = new Queue<float>();

        // Called whenever PCM bytes arrive
        handler.onDataReceived += (bytes) =>
        {
            // only iterate full frames of 2 bytes
            int limit = bytes.Length - (bytes.Length % 2);
            for (int i = 0; i < limit; i += 2)
            {
                short s = (short)(bytes[i] | (bytes[i + 1] << 8));
                float f = s / 32768f;
                lock (sampleQueue) { sampleQueue.Enqueue(f); }
            }
        };

        // create a streaming clip
        AudioClip clip = AudioClip.Create(
            "TTSRealtime",
            maxSamples,
            channels,
            sampleRate,
            true,
            // this callback is called whenever Unity needs more samples
            (float[] data) =>
            {
                lock (sampleQueue)
                {
                    for (int i = 0; i < data.Length; i++)
                    {
                        data[i] = sampleQueue.Count > 0
                            ? sampleQueue.Dequeue()
                            : 0f;
                    }
                }
            },
            null
        );

        // Tell the caller “here’s your clip” but don’t play it:
        onClipReady?.Invoke(clip);

        // fire off request and yield...
        yield return uwr.SendWebRequest();

        if (uwr.result != UnityWebRequest.Result.Success)
            Debug.LogError($"TTS streaming failed: {uwr.error}");
    }

    public IEnumerator StreamChatCompletion(
        List<ChatMessage> messages,
        Action<string> onDeltaReceived,
        Action onComplete,
        Action<string> onError
    )
    {
        // 1) Build payload
        var payload = new {
            model       = modelName,
            messages    = messages,
            temperature = 0.7f,
            max_tokens  = 2048,
            stream      = true
        };
        string json = JsonConvert.SerializeObject(payload);
        byte[] body = Encoding.UTF8.GetBytes(json);

        // 2) Create our custom handler
        var handler = new ChatStreamDownloadHandler(onDeltaReceived, onComplete);

        // 3) Fire the request
        using var uwr = new UnityWebRequest(chatCompletionEndpoint, "POST") {
            uploadHandler   = new UploadHandlerRaw(body) { contentType = "application/json" },
            downloadHandler = handler
        };
        uwr.SetRequestHeader("Authorization", $"Bearer {apiKey}");
        yield return uwr.SendWebRequest();

        if (uwr.result != UnityWebRequest.Result.Success)
            onError?.Invoke(uwr.error);
    }

    // =======================
    // DownloadHandler subclass
    // =======================
    class ChatStreamDownloadHandler : DownloadHandlerScript
    {
        readonly Action<string> _onDelta;
        readonly Action        _onComplete;

        public ChatStreamDownloadHandler(Action<string> onDelta, Action onComplete)
            : base(new byte[1 << 14]) // 16K buffer
        {
            _onDelta    = onDelta;
            _onComplete = onComplete;
        }

        protected override bool ReceiveData(byte[] data, int dataLength)
        {
            if (dataLength <= 0) return true;

            // Convert chunk to text
            var chunk = Encoding.UTF8.GetString(data, 0, dataLength);
            foreach (var line in chunk.Split('\n'))
            {
                if (!line.StartsWith("data: ")) continue;
                var payload = line.Substring(6).Trim();
                if (payload == "[DONE]")
                {
                    _onComplete?.Invoke();
                }
                else
                {
                    try
                    {
                        var resp = JsonConvert.DeserializeObject<ChatCompletionStreamResponse>(payload);
                        var delta = resp.choices[0].delta.content;
                        if (!string.IsNullOrEmpty(delta))
                            _onDelta?.Invoke(delta);
                    }
                    catch
                    {
                        // ignore parse errors
                    }
                }
            }
            return true;
        }
    }

    // a DownloadHandler that raises an event for each received data block
    public class StreamingDownloadHandler : DownloadHandlerScript
    {
        // raised whenever Unity gets a new byte[] chunk
        public event Action<byte[]> onDataReceived;

        public StreamingDownloadHandler() : base() { }

        protected override bool ReceiveData(byte[] data, int dataLength)
        {
            if (dataLength > 0)
            {
                // make a right‐sized copy
                var chunk = new byte[dataLength];
                Array.Copy(data, 0, chunk, 0, dataLength);

                // invoke with the exact length
                onDataReceived?.Invoke(chunk);
            }
            return true;
        }
    }

    /// <summary>
    /// Saves an audio clip to file.
    /// </summary>
    public string SaveSpeechToFile(AudioClip clip, string directory, string baseFilename)
    {
        if (!Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }
        
        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string filename = $"{timestamp}_{baseFilename}.wav";
        string filepath = Path.Combine(directory, filename);
        
        // Note: Conversion of AudioClip to WAV is not implemented here.
        return filepath;
    }

    public static Task<UnityWebRequest> AwaitWebRequest(UnityWebRequest request)
    {
        var tcs = new TaskCompletionSource<UnityWebRequest>();

        request.SendWebRequest().completed += _ => {
            tcs.SetResult(request);
        };

        return tcs.Task;
    }

}