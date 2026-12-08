using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using OpenAIModels;

// disambiguate CommonUsages
using ISXR = UnityEngine.InputSystem.CommonUsages;
using XR   = UnityEngine.XR.CommonUsages;

public class VoiceAIIntegrationManager : MonoBehaviour
{
    [Header("Core Components")]
    [SerializeField] private VideoPlayer360Controller videoController;
    [SerializeField] private AudioRecorder audioRecorder;
    [SerializeField] private ImageCaptureService imageCaptureService;
    [SerializeField] private OpenAIService openAIService;
    [SerializeField] private TextToSpeechPlayer ttsPlayer;
    [SerializeField] private ConversationManager conversationManager;
    
    [Header("UI Elements")]
    [SerializeField] private Canvas mainCanvas;
    [SerializeField] private Text statusText;
    [SerializeField] private Text transcriptionText;
    [SerializeField] private Text conversationHistoryText;
    [SerializeField] private RawImage capturedImagePreview;
    [SerializeField] private Button inquiryButton;
        
    [Header("Audio Source Settings")]
    // Use a GameObject field so you can drag the whole Music GameObject from the Hierarchy.
    [SerializeField] private GameObject musicGameObject;
    private AudioSource musicAudioSource;

    [SerializeField] private GameObject secondAudioGameObject;

    // VoiceAIIntegrationManager.cs
    [SerializeField] private ProfileManager profileManager;
    private AudioSource secondAudioSource;

    private XRController rightController;
    private XRController leftController;

    private const string LogPrefix = "[VoiceAIIntegrationManager]";
    
    // State management
    private bool isProcessingInquiry = false;
    private bool isWaitingForFollowUp = false;
    private string currentBase64Image = "";


    private UserProfile activeProfile;

    private void Start()
    {
        // Initialize required components
        InitializeComponents();
        
        // Retrieve the AudioSource from the Music GameObject
        if (musicGameObject != null)
        {
            musicAudioSource = musicGameObject.GetComponent<AudioSource>();
            if (musicAudioSource != null)
            {
                Debug.Log("Music AudioSource assigned successfully");
            }
            else
            {
                Debug.LogError("No AudioSource found on the assigned Music GameObject.");
            }
        }

        if (secondAudioGameObject != null)
        {
            secondAudioSource = secondAudioGameObject.GetComponent<AudioSource>();
            if (secondAudioSource == null)
                Debug.LogError("No AudioSource found on the second Audio GameObject.");
        }

        else
        {
            Debug.LogWarning("No Music GameObject assigned.");
        }
        
        // Set up UI - assign inquiry button listener
        if (inquiryButton != null)
            inquiryButton.onClick.AddListener(StartInquiry);

        UpdateStatus("Ready. Press B when paused to start an inquiry.");

        // Load profile + apply TTS
        StartCoroutine(InitProfileAndTts());
        }
    
    private IEnumerator InitProfileAndTts()
    {
        if (profileManager != null)
        {
            yield return StartCoroutine(profileManager.LoadProfile());
            activeProfile = profileManager.CurrentProfile;

            // Apply TTS voice/instructions from profile (model stays gpt-4o-mini-tts)
            if (ttsPlayer != null && activeProfile != null)
            {
                ttsPlayer.SetVoice(profileManager.TtsVoice());
                ttsPlayer.SetInstructions(profileManager.TtsInstructions());
            }
        }
        else
        {
            Debug.LogWarning("[VoiceAI] No ProfileManager assigned; using default prompts.");
        }
    }
    private void Update()
    {
        // Reacquire right-hand controller
        if (rightController == null || !rightController.added)
        {
            foreach (var device in InputSystem.devices)
            {
                if (device is XRController xr && xr.usages.Any(u => u == ISXR.RightHand))
                {
                    rightController = xr;
                    Debug.Log($"{LogPrefix} Right controller assigned: {xr.name}");
                    break;
                }
            }
        }

        // Handle A and B button inputs
        if (rightController != null && rightController.added)
        {
            var aButton = rightController.TryGetChildControl<ButtonControl>("primaryButton");
            var bButton = rightController.TryGetChildControl<ButtonControl>("secondaryButton");

            // only respond to A if we're not in the middle of an inquiry or follow-up
            if (!isProcessingInquiry && !isWaitingForFollowUp
                && aButton != null && aButton.wasPressedThisFrame)
            {
                Debug.Log("[VoiceAIIntegrationManager] A button pressed.");
                HapticPulse(rightController, 0.3f, 0.1f);
                TogglePlayback();
            }

            // B → Capture image and start inquiry, but only if both streams are paused
            if (!isProcessingInquiry && !isWaitingForFollowUp
                && bButton != null && bButton.wasPressedThisFrame)
            {
                bool videoPaused = videoController?.IsPaused() ?? false;
                bool audioPaused = musicAudioSource == null || !musicAudioSource.isPlaying;

                if (videoPaused && audioPaused)
                {
                    HapticPulse(rightController, 0.3f, 0.1f);
                    Debug.Log("[VoiceAIIntegrationManager] B button pressed while paused. Capturing image and starting inquiry.");

                    // kick off your AI pipeline
                    StartInquiry();
                }
                else
                {
                    Debug.LogWarning("[VoiceAIIntegrationManager] B pressed but playback isn't paused. Press A first to pause.");
                    UpdateStatus("Please pause (A) before capturing (B).");
                }
            }
        }

        // Reacquire left-hand controller if needed
        if (leftController == null || !leftController.added)
        {
            foreach (var device in InputSystem.devices)
            {
                if (device is XRController xr && xr.usages.Any(u => u == ISXR.LeftHand))
                {
                    leftController = xr;
                    Debug.Log($"{LogPrefix} Left controller assigned: {xr.name}");
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Send a short haptic impulse to the given XRController.
    /// </summary>
    private void HapticPulse(XRController controller, float amplitude, float duration)
    {
        if (controller is XRControllerWithRumble rumble)
            rumble.SendImpulse(amplitude, duration);
    }

    private void TogglePlayback()
    {
        if (videoController != null)
        {
            if (videoController.IsPaused()) videoController.Play();
            else                            videoController.Pause();
        }

        ToggleAudio(musicAudioSource);
        ToggleAudio(secondAudioSource);
    }

    private void ToggleAudio(AudioSource source)
    {
        if (source != null)
        {
            if (source.isPlaying)
            {
                source.Pause();
                Debug.Log($"{source.gameObject.name} paused");
            }
            else
            {
                source.Play();
                Debug.Log($"{source.gameObject.name} resumed");
            }
        }
    }
    
    /// <summary>
    /// Finds and assigns required components at runtime if not already set.
    /// </summary>
    private void InitializeComponents()
    {
        if (videoController == null) {
            videoController = FindObjectOfType<VideoPlayer360Controller>();
            if (videoController == null)
                Debug.LogError("VideoPlayer360Controller not found");
        }
        if (audioRecorder == null)
            audioRecorder = FindObjectOfType<AudioRecorder>();
            
        if (imageCaptureService == null)
            imageCaptureService = FindObjectOfType<ImageCaptureService>();
            
        if (openAIService == null)
            openAIService = FindObjectOfType<OpenAIService>();
            
        if (ttsPlayer == null)
            ttsPlayer = FindObjectOfType<TextToSpeechPlayer>();
            
        if (conversationManager == null)
            conversationManager = FindObjectOfType<ConversationManager>();
        
        if (videoController == null)
            Debug.LogError("VideoPlayer360Controller not found");
        if (audioRecorder == null)
            Debug.LogError("AudioRecorder not found");
        if (imageCaptureService == null)
            Debug.LogError("ImageCaptureService not found");
        if (openAIService == null)
            Debug.LogError("OpenAIService not found");
        if (ttsPlayer == null)
            Debug.LogError("TextToSpeechPlayer not found");
        if (conversationManager == null)
            Debug.LogError("ConversationManager not found");
    }
    
    /// <summary>
    /// Starts a new inquiry by pausing the video and beginning the process.
    /// </summary>
    public void StartInquiry()
    {
        if (isProcessingInquiry)
            return;
            
        // Pause video playback if playing
        if (videoController != null && !videoController.IsPaused())
            videoController.Pause();
            
        StartCoroutine(ProcessInquiry());
    }
    
    /// <summary>
    /// Processes the user's inquiry by capturing the scne image, recording audio, sending data to OpenAI, and playing a TTS response.
    /// </summary>
    private IEnumerator ProcessInquiry()
    {
        isProcessingInquiry = true;
        UpdateStatus("Processing inquiry...");

        // Recapture image when inquiry starts
        string newImage = CaptureAndStoreView();
        if (string.IsNullOrEmpty(newImage))
        {
            UpdateStatus("Failed to capture view. Try again.");
            isProcessingInquiry = false;
            yield break;
        }
        
        // Play a listening prompt if available
        if (audioRecorder != null)
            audioRecorder.PlayFeedbackPrompt(FeedbackPromptType.Listening);
        
        // Wait until the AudioSource has finished playing
        AudioSource src = audioRecorder.GetFeedbackSource();
        yield return new WaitWhile(() => src.isPlaying);
        
        // Record the user's question
        if (audioRecorder != null)
            audioRecorder.StartRecording();
        UpdateStatus("Recording... (speak now)");
        // wait until recorder auto‐stops on silence
        float recordTimer = 0f;
        while (audioRecorder.IsRecording() && recordTimer < 10f)
        {
            recordTimer += Time.deltaTime;
            yield return null;
        }

        audioRecorder.StopRecording();
       
        // Save user’s question audio
        string userAudioPath = audioRecorder.SaveRecordingToFile("question");
                
        // Retrieve recorded audio data
        byte[] audioData = (audioRecorder != null) ? audioRecorder.GetWavBytes() : null;
        if (audioData == null || audioData.Length == 0)
        {
            UpdateStatus("No audio recorded. Try again.");
            isProcessingInquiry = false;
            yield break;
        }
        
        // Transcribe the recorded audio
        string userQuestion = "";
        if (openAIService != null)
        {
            UpdateStatus("Transcribing audio...");
            var transcriptionTask = openAIService.TranscribeAudio(audioData);
            while (!transcriptionTask.IsCompleted)
                yield return null;
            try
            {
                userQuestion = transcriptionTask.Result;
            }
            catch (Exception e)
            {
                UpdateStatus($"Error transcribing audio: {e.Message}");
                isProcessingInquiry = false;
                yield break;
            }
            
            if (transcriptionText != null)
                transcriptionText.text = $"You: {userQuestion}";
            Debug.Log($"Transcribed: {userQuestion}");
        }
        
        if (string.IsNullOrEmpty(userQuestion))
        {
            UpdateStatus("No valid speech detected. Try again.");
            isProcessingInquiry = false;
            yield break;
        }
        
        
        // Add user's question to conversation history
        if (conversationManager != null)
            conversationManager.AddUserMessage(userQuestion);
        
        // Stream the AI description token-by-token
        if (openAIService != null)
        {
            UpdateStatus("Streaming AI response…");

            // Accumulate incoming deltas
            var sb = new System.Text.StringBuilder();

            // --- build messages using the active profile ---
            string systemText =
                profileManager?.SystemPrompt()
                ?? "You're an experienced and professional audio describer. Provide accurate and concise descriptions of the scene based only on what is visible. Use present tense. Keep under 50 words.";

            // user text = (their question) + (template + word target) + (image)
            var contentParts = new List<OpenAIModels.MessageContent> {
                OpenAIModels.MessageContent.CreateTextContent(userQuestion),
                OpenAIModels.MessageContent.CreateTextContent(
                    $"{profileManager?.UserTemplate() ?? "Describe only what is visible, present tense."} " +
                    $"Keep ≈{(profileManager?.TargetWords() ?? 30)} words; vivid and concrete. " +
                    "Do not mention rules or that this is a still image."
                ),
                OpenAIModels.MessageContent.CreateImageContent(currentBase64Image)
            };

            var systemMessage = new OpenAIModels.ChatMessage("system", systemText);
            var userMessage   = new OpenAIModels.ChatMessage("user", contentParts);

            // assemble + history
            var streamingMessages = new List<OpenAIModels.ChatMessage> { systemMessage, userMessage };
            var history = conversationManager?.GetConversationHistory();
            if (history != null && history.Count > 0)
                streamingMessages.AddRange(history);


            // Kick off streaming call
            yield return StartCoroutine(openAIService.StreamChatCompletion(
                messages: streamingMessages,

                onDeltaReceived: delta =>
                {
                    sb.Append(delta);
                    if (transcriptionText == null)
                        return;

                    transcriptionText.text = sb.ToString();
                    ttsPlayer.StreamSpeak(delta);     // ← send each delta to TTS immediately
                },

                onComplete: () =>
                {
                    // assemble & log the final response
                    string finalText = sb.ToString();
                    Debug.Log($"[Parsed AI Response] {finalText}");
                    if (conversationManager != null)
                        conversationManager.AddAssistantMessage(finalText);
                    UpdateConversationDisplay();

                    StartCoroutine(PlayTTS(finalText));
                },

                onError: err =>
                {
                    Debug.LogError($"[AI Stream Error] {err}");
                    UpdateStatus("AI error: " + err);
                    isProcessingInquiry = false;
                }
            ));
        }

        else
        {
            UpdateStatus("OpenAI service not available");
            isProcessingInquiry = false;
        }
    }

    private IEnumerator PlayTTS(string text)
    {
        UpdateStatus("Converting to speech…");
        // 1) subscribe
        ttsPlayer.PlaybackFinished += OnTTSPlaybackFinished;
        // 2) fire off TTS
        yield return StartCoroutine(ttsPlayer.SpeakAndWait(text));
    }

    private void OnTTSPlaybackFinished()
    {
        // unsubscribe immediately, so we don’t fire twice
        ttsPlayer.PlaybackFinished -= OnTTSPlaybackFinished;
        Debug.Log("[VoiceAIIntegrationManager] TTS done, prompting follow-up");
        StartCoroutine(PromptForFollowUp());
    }

    /// <summary>
    /// Prompts the user for a follow-up question by playing a feedback prompt.
    /// </summary>
    private IEnumerator PromptForFollowUp()
    {
        Debug.Log("[VoiceAI] ➡ PromptForFollowUp() running");
        isWaitingForFollowUp = true;

        // Play via audioRecorder
        Debug.Log("[VoiceAI] ▶ Playing follow-up prompt via audioRecorder");
        audioRecorder.PlayFeedbackPrompt(FeedbackPromptType.FollowUp);
        
        var fbSrc = audioRecorder.GetFeedbackSource();
        Debug.Log($"[VoiceAI] feedback source clip name: {fbSrc.clip?.name}, isPlaying={fbSrc.isPlaying}");
        yield return new WaitWhile(() => fbSrc.isPlaying);
        Debug.Log("[VoiceAI] ◀ Follow-up prompt is done");
        
        UpdateStatus("Do you have a follow-up question? (Y/N)");

        while (true)
        {
            if (leftController != null && leftController.added)
            {
                var yesButton = leftController?.TryGetChildControl<ButtonControl>("secondaryButton");   // X button (usually)
                var noButton = leftController?.TryGetChildControl<ButtonControl>("primaryButton");  // Y button (usually)

                if (yesButton != null && yesButton.wasPressedThisFrame)
                {
                    Debug.Log("[VoiceAI] ✅ Y button (Yes) pressed.");
                    HapticPulse(leftController, 0.3f, 0.1f);
                    StartCoroutine(ProcessFollowUp());
                    yield break;
                }
                if (noButton != null && noButton.wasPressedThisFrame)
                {
                    Debug.Log("[VoiceAI] ❌ X button (No) pressed.");
                    HapticPulse(leftController, 0.3f, 0.1f);
                    StartCoroutine(HandleNoFollowUp());
                    yield break;
                }

            }
            yield return null;
        }
    }
    
    /// <summary>
    /// Processes a follow-up question in a similar way to the initial inquiry.
    /// </summary>
    private IEnumerator ProcessFollowUp()
    {
        isProcessingInquiry = true;
        isWaitingForFollowUp = false;

        // Recapture image when follow-up starts
        string newImage = CaptureAndStoreView();
        if (string.IsNullOrEmpty(newImage))
        {
            UpdateStatus("Failed to capture view. Try again.");
            isProcessingInquiry = false;
            yield break;
        }
        
        // Play prompt
        if (audioRecorder != null)
            audioRecorder.PlayFeedbackPrompt(FeedbackPromptType.Listening);
        
        // Wait until it finishes
        var src = audioRecorder.GetFeedbackSource();
        yield return new WaitWhile(() => src.isPlaying);
        
        if (audioRecorder != null)
            audioRecorder.StartRecording();
        UpdateStatus("Recording follow-up... (speak now)");
        // wait until recorder auto‐stops on silence
        float recordTimer = 0f;
        while (audioRecorder.IsRecording() && recordTimer < 10f)
        {
            recordTimer += Time.deltaTime;
            yield return null;
        }

        audioRecorder.StopRecording();

        // Save user’s question audio
        string userAudioPath = audioRecorder.SaveRecordingToFile("question");
        
        byte[] audioData = (audioRecorder != null) ? audioRecorder.GetWavBytes() : null;
        if (audioData == null || audioData.Length == 0)
        {
            UpdateStatus("No audio recorded. Try again.");
            isProcessingInquiry = false;
            yield break;
        }
        
        string followUpQuestion = "";
        if (openAIService != null)
        {
            UpdateStatus("Transcribing follow-up...");
            var transcriptionTask = openAIService.TranscribeAudio(audioData);
            while (!transcriptionTask.IsCompleted)
                yield return null;
            try
            {
                followUpQuestion = transcriptionTask.Result;
            }
            catch (Exception e)
            {
                UpdateStatus($"Error transcribing follow-up: {e.Message}");
                isProcessingInquiry = false;
                yield break;
            }
            
            if (transcriptionText != null)
                transcriptionText.text = $"You: {followUpQuestion}";
            Debug.Log($"Transcribed follow-up: {followUpQuestion}");
        }
        
        if (string.IsNullOrEmpty(followUpQuestion))
        {
            UpdateStatus("No valid speech detected. Try again.");
            isProcessingInquiry = false;
            yield break;
        }
        
        string lowercaseQuestion = followUpQuestion.ToLower().Trim();
        if (lowercaseQuestion == "exit" || lowercaseQuestion == "quit")
        {
            ResumeVideoPlayback();
            yield break;
        }
        
        if (conversationManager != null)
            conversationManager.AddUserMessage(followUpQuestion);
        
        if (openAIService != null)
        {
            UpdateStatus("Streaming AI response for follow-up…");
            var sb = new System.Text.StringBuilder();

            // --- build follow-up messages using the active profile ---
            string systemTextFU =
                profileManager?.SystemPrompt()
                ?? "You're an experienced and professional audio describer. Provide accurate and concise descriptions of the scene based only on what is visible. Use present tense. Keep under 50 words.";

            var contentPartsFU = new List<OpenAIModels.MessageContent> {
                OpenAIModels.MessageContent.CreateTextContent(followUpQuestion),
                OpenAIModels.MessageContent.CreateTextContent(
                    $"{profileManager?.UserTemplate() ?? "Describe only what is visible, present tense."} " +
                    $"Keep ≈{(profileManager?.TargetWords() ?? 30)} words; vivid and concrete. " +
                    "Do not mention rules or that this is a still image."
                ),
                OpenAIModels.MessageContent.CreateImageContent(currentBase64Image)
            };

            var systemMessage = new OpenAIModels.ChatMessage("system", systemTextFU);
            var userMessage   = new OpenAIModels.ChatMessage("user", contentPartsFU);

            var streamingMessages = new List<OpenAIModels.ChatMessage> { systemMessage, userMessage };
            var history = conversationManager?.GetConversationHistory();
            if (history != null && history.Count > 0)
                streamingMessages.AddRange(history);


            // stream it
            yield return StartCoroutine(openAIService.StreamChatCompletion(
                messages: streamingMessages,

                onDeltaReceived: delta =>
                {
                    sb.Append(delta);
                    if (transcriptionText == null)
                        return;

                    transcriptionText.text = sb.ToString();
                    ttsPlayer.StreamSpeak(delta);     // ← send each delta to TTS immediately
                },

                onComplete: () => {
                    var finalText = sb.ToString();
                    Debug.Log($"[Parsed AI Response – follow-up] {finalText}");
                    conversationManager?.AddAssistantMessage(finalText);
                    UpdateConversationDisplay();
                    StartCoroutine(PlayTTS(finalText));
                },

                onError: err => {
                    Debug.LogError($"[AI Stream Error – follow-up] {err}");
                    UpdateStatus("AI error: " + err);
                    isProcessingInquiry = false;
                }
            ));
        }
        else
        {
            UpdateStatus("OpenAI service not available");
            isProcessingInquiry = false;
        }
    }
    // new coroutine to handle the “No” case
    private IEnumerator HandleNoFollowUp()
    {
        isWaitingForFollowUp = false;   // stop listening for Y/N
        UpdateStatus("Okay, resuming video...");
        
        // save conversation text
        conversationManager.SaveConversation();


        // play the playbackPrompt
        if (audioRecorder != null)
            audioRecorder.PlayFeedbackPrompt(FeedbackPromptType.Playback);

        // wait for it to finish
        var src = audioRecorder.GetFeedbackSource();
        yield return new WaitWhile(() => src.isPlaying);

        // resume
        ResumeVideoPlayback();

        isProcessingInquiry = false;
        currentBase64Image = null;
    }
    
    /// <summary>
    /// Updates the UI status text and prints the status to the Console.
    /// </summary>
    private void UpdateStatus(string message)
    {
        if (statusText != null)
            statusText.text = message;
        Debug.Log(message);
    }
    
    /// <summary>
    /// Updates the conversation display. Implement your own UI logic here.
    /// </summary>
    private void UpdateConversationDisplay()
    {
        // Your custom conversation UI update logic
    }
    
    /// <summary>
    /// Resumes video playback, music, and resets processing flags.
    /// </summary>
    private void ResumeVideoPlayback()
    {
        if (videoController != null)
            videoController.Play();

        ResumeAudio(musicAudioSource);
        ResumeAudio(secondAudioSource);

        isProcessingInquiry = false;
        isWaitingForFollowUp = false;

        UpdateStatus("Video and music resumed. Press A to ask again.");
    }

    private void ResumeAudio(AudioSource source)
    {
        if (source != null && !source.isPlaying)
        {
            source.Play();
            Debug.Log($"{source.gameObject.name} resumed");
        }
    }

    private string CaptureAndStoreView()
    {
        if (imageCaptureService == null)
        {
            Debug.LogError("ImageCaptureService is null.");
            return null;
        }

        // Capture Texture2D for display
        Texture2D capturedTexture = imageCaptureService.CaptureView();
        if (capturedImagePreview != null && capturedTexture != null)
        {
            capturedImagePreview.texture = capturedTexture;
            capturedImagePreview.gameObject.SetActive(true);
        }

        if (capturedTexture == null)
        {
            Debug.LogError("Failed to capture camera view.");
            return null;
        }

        // Save to file (optional)
        string savedPath = imageCaptureService.SaveCaptureToFile("inquiryShot");
        Debug.Log($"Screenshot saved to: {savedPath}");

        // Save Base64 image
        string base64 = imageCaptureService.CaptureViewAsBase64();
        currentBase64Image = base64;
        return base64;
    }


}