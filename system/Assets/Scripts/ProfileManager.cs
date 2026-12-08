using System;
using System.Collections.Generic;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;

/// Matches your JSON
[Serializable] public class UserProfile {
    public string name;
    public string slug;
    public Preferences preferences;
    public ADPrompt ad_prompt;
    public TTS tts;
}
[Serializable] public class Preferences {
    public int detail_target_words;
    public List<string> focus_categories;
    public string avoid;
    public string extra_desc_notes;
}
[Serializable] public class ADPrompt {
    public string system;
    public string user_template;
    public GPT5 gpt5;
}
[Serializable] public class GPT5 {
    public string text_verbosity;   // e.g., "low"
    public string reasoning_effort; // e.g., "minimal"
}
[Serializable] public class TTS {
    public string model;        // keep your existing "gpt-4o-mini-tts"
    public string voice;        // e.g., shimmer
    public string instructions; // long style string
}

public class ProfileManager : MonoBehaviour
{
    [Header("Profile selection")]
    [SerializeField] private string activeProfileSlug = "example";

    public UserProfile CurrentProfile { get; private set; }

    /// Load order:
    /// 1) persistentDataPath/UserProfile/{slug}.json (override after build)
    /// 2) StreamingAssets/Profiles/{slug}.json (bundled with app)
    /// 3) (optional) Resources/Profiles/{slug} as TextAsset fallback
    public IEnumerator LoadProfile()
    {
        string json = null;

        // 1) Persistent override
        string pPath = Path.Combine(Application.persistentDataPath, "UserProfile", activeProfileSlug + ".json");
        if (File.Exists(pPath))
        {
            json = File.ReadAllText(pPath, System.Text.Encoding.UTF8);
        }
        else
        {
            // 2) StreamingAssets
            string sPath = Path.Combine(Application.streamingAssetsPath, "Profiles", activeProfileSlug + ".json");
            if (sPath.Contains("://")) // Android/Quest uses jar URL
            {
                using (var uwr = UnityWebRequest.Get(sPath))
                {
                    yield return uwr.SendWebRequest();
                    if (uwr.result == UnityWebRequest.Result.Success)
                        json = uwr.downloadHandler.text;
                    else
                        Debug.LogError($"Profile load error: {uwr.error}");
                }
            }
            else if (File.Exists(sPath))
            {
                json = File.ReadAllText(sPath, System.Text.Encoding.UTF8);
            }
            else
            {
                // 3) Resources fallback (optional)
                var ta = Resources.Load<TextAsset>("Profiles/" + activeProfileSlug);
                if (ta != null) json = ta.text;
            }
        }

        if (string.IsNullOrEmpty(json))
        {
            Debug.LogError($"[ProfileManager] Profile not found for slug '{activeProfileSlug}'.");
            yield break;
        }

        try
        {
            CurrentProfile = JsonConvert.DeserializeObject<UserProfile>(json);
            Debug.Log($"[ProfileManager] Loaded profile: {CurrentProfile?.name} ({CurrentProfile?.slug})");
        }
        catch (Exception e)
        {
            Debug.LogError($"[ProfileManager] JSON parse error: {e.Message}");
        }
    }

    // Convenience accessors
    public string SystemPrompt()      => CurrentProfile?.ad_prompt?.system;
    public string UserTemplate()      => CurrentProfile?.ad_prompt?.user_template;
    public int    TargetWords()       => CurrentProfile?.preferences?.detail_target_words ?? 30;
    public string Gpt5Verbosity()     => CurrentProfile?.ad_prompt?.gpt5?.text_verbosity;
    public string Gpt5Effort()        => CurrentProfile?.ad_prompt?.gpt5?.reasoning_effort;
    public string TtsVoice()          => CurrentProfile?.tts?.voice;
    public string TtsInstructions()   => CurrentProfile?.tts?.instructions;
    public string TtsModel()          => CurrentProfile?.tts?.model;
}