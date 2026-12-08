using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using OpenAIModels;

/// <summary>
/// Manages conversation history and user profiles
/// </summary>
public class ConversationManager : MonoBehaviour
{
    [Header("Storage Settings")]
    [SerializeField] private string userProfileDirectory = "UserProfile";
    [SerializeField] private string conversationHistoryDirectory = "ConversationHistory";
    
    private List<ChatMessage> currentConversation = new List<ChatMessage>();
    private string userProfileData = "";
    
    private void Start()
    {
        // Create directories if they don't exist
        string profilePath = Path.Combine(Application.persistentDataPath, userProfileDirectory);
        string historyPath = Path.Combine(Application.persistentDataPath, conversationHistoryDirectory);
        
        if (!Directory.Exists(profilePath))
        {
            Directory.CreateDirectory(profilePath);
        }
        
        if (!Directory.Exists(historyPath))
        {
            Directory.CreateDirectory(historyPath);
        }
        
        // Load user profile
        LoadUserProfile();
    }
    
    /// <summary>
    /// Adds a user message to the conversation history
    /// </summary>
    public void AddUserMessage(string message)
    {
        ChatMessage userMessage = new ChatMessage("user", message);
        currentConversation.Add(userMessage);
    }
    
    /// <summary>
    /// Adds an assistant message to the conversation history
    /// </summary>
    public void AddAssistantMessage(string message)
    {
        ChatMessage assistantMessage = new ChatMessage("assistant", message);
        currentConversation.Add(assistantMessage);
    }
    
    /// <summary>
    /// Returns the current conversation history
    /// </summary>
    public List<ChatMessage> GetConversationHistory()
    {
        return currentConversation;
    }
    
    /// <summary>
    /// Clears the current conversation history
    /// </summary>
    public void ClearConversation()
    {
        currentConversation.Clear();
    }
    
    /// <summary>
    /// Saves the current conversation to a file
    /// </summary>
    public void SaveConversation()
    {
        if (currentConversation.Count == 0)
        {
            Debug.LogWarning("No conversation to save");
            return;
        }
        
        try
        {
            // Create timestamped filename
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string filename = $"{timestamp}_conversation.txt";
            string filepath = Path.Combine(Application.persistentDataPath, conversationHistoryDirectory, filename);
            
            // Convert conversation to text
            string transcript = "Conversation History:\n";
            foreach (ChatMessage message in currentConversation)
            {
                transcript += $"{message.role}: {message.content}\n";
            }
            
            // Write to file
            File.WriteAllText(filepath, transcript);
            
            Debug.Log($"Conversation saved to {filepath}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Error saving conversation: {e.Message}");
        }
    }
    
    /// <summary>
    /// Loads the user profile from files
    /// </summary>
    public string LoadUserProfile()
    {
        string profilePath = Path.Combine(Application.persistentDataPath, userProfileDirectory);
        List<string> contentParts = new List<string>();
        
        try
        {
            if (Directory.Exists(profilePath))
            {
                // Load all files in the user profile directory
                string[] files = Directory.GetFiles(profilePath);
                
                foreach (string file in files)
                {
                    string extension = Path.GetExtension(file).ToLower();
                    
                    if (extension == ".txt")
                    {
                        contentParts.Add(File.ReadAllText(file));
                    }
                    else if (extension == ".json")
                    {
                        contentParts.Add(File.ReadAllText(file));
                    }
                    // PDF handling would require a PDF library
                }
            }
            
            // Combine all content
            userProfileData = string.Join("\n\n", contentParts);
            
            return userProfileData;
        }
        catch (Exception e)
        {
            Debug.LogError($"Error loading user profile: {e.Message}");
            return "";
        }
    }
    
    /// <summary>
    /// Returns the loaded user profile data
    /// </summary>
    public string GetUserProfileData()
    {
        return userProfileData;
    }
    
    /// <summary>
    /// Loads previous conversation history
    /// </summary>
    public string LoadConversationHistory()
    {
        string historyPath = Path.Combine(Application.persistentDataPath, conversationHistoryDirectory);
        List<string> historyParts = new List<string>();
        
        try
        {
            if (Directory.Exists(historyPath))
            {
                // Get all text files in the conversation history directory
                string[] files = Directory.GetFiles(historyPath, "*.txt");
                
                // Sort files by name (which includes timestamp)
                Array.Sort(files);
                
                foreach (string file in files)
                {
                    historyParts.Add(File.ReadAllText(file));
                }
            }
            
            return string.Join("\n\n", historyParts);
        }
        catch (Exception e)
        {
            Debug.LogError($"Error loading conversation history: {e.Message}");
            return "";
        }
    }
}