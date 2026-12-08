using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;

namespace OpenAIModels
{
    [Serializable]
    public class ChatMessage
    {
        [JsonProperty("role")]
        public string role { get; set; }

        // Use an object so that for system messages, it's a string, and for user messages you can pass a list.
        [JsonProperty("content")]
        public object content { get; set; }

        // Parameterless constructor for deserialization.
        public ChatMessage() { }

        /// <summary>
        /// Constructor for simple text content (e.g., system message).
        /// </summary>
        public ChatMessage(string role, string textContent)
        {
            this.role = role;
            this.content = textContent;
        }

        /// <summary>
        /// Constructor for content as a list of MessageContent parts (e.g., for user messages).
        /// </summary>
        public ChatMessage(string role, List<MessageContent> contentList)
        {
            this.role = role;
            this.content = contentList;
        }
    }

    [Serializable]
    public class MessageContent
    {
        [JsonProperty("type")]
        public string type { get; set; }

        [JsonProperty("text", NullValueHandling = NullValueHandling.Ignore)]
        public string text { get; set; }

        [JsonProperty("image_url", NullValueHandling = NullValueHandling.Ignore)]
        public ImageUrl image_url { get; set; }

        // Parameterless constructor for deserialization.
        public MessageContent() { }

        public static MessageContent CreateTextContent(string text)
        {
            return new MessageContent { type = "text", text = text };
        }

        public static MessageContent CreateImageContent(string base64Image)
        {
            return new MessageContent
            {
                type = "image_url",
                image_url = new ImageUrl
                {
                    url = $"data:image/png;base64,{base64Image}",
                    detail = "high"
                }
            };
        }
    }

    [Serializable]
    public class ImageUrl
    {
        [JsonProperty("url")]
        public string url { get; set; }

        [JsonProperty("detail")]
        public string detail { get; set; }

        // Parameterless constructor for deserialization.
        public ImageUrl() { }
    }

    [Serializable]
    public class ChatCompletionRequest
    {
        [JsonProperty("model")]
        public string model { get; set; }

        [JsonProperty("messages")]
        public List<ChatMessage> messages { get; set; }

        [JsonProperty("temperature")]
        public float temperature { get; set; } = 0.7f;

        [JsonProperty("max_tokens")]
        public int max_tokens { get; set; } = 16384;
    }

    [Serializable]
    public class ChatCompletionResponse
    {
        [JsonProperty("id")]
        public string id { get; set; }

        [JsonProperty("object")]
        public string @object { get; set; }

        [JsonProperty("created")]
        public long created { get; set; }

        [JsonProperty("model")]
        public string model { get; set; }

        [JsonProperty("choices")]
        public List<Choice> choices { get; set; }

        [JsonProperty("usage")]
        public Usage usage { get; set; }
    }

    [Serializable]
    public class Choice
    {
        [JsonProperty("index")]
        public int index { get; set; }

        [JsonProperty("message")]
        public ChatMessage message { get; set; }

        [JsonProperty("finish_reason")]
        public string finish_reason { get; set; }
    }

    [Serializable]
    public class Usage
    {
        [JsonProperty("prompt_tokens")]
        public int prompt_tokens { get; set; }

        [JsonProperty("completion_tokens")]
        public int completion_tokens { get; set; }

        [JsonProperty("total_tokens")]
        public int total_tokens { get; set; }
    }

    [Serializable]
    public class AudioTranscriptionRequest
    {
        [JsonProperty("model")]
        public string model { get; set; } = "whisper-1";

        [JsonProperty("language")]
        public string language { get; set; } = "en";
    }

    [Serializable]
    public class AudioTranscriptionResponse
    {
        [JsonProperty("text")]
        public string text { get; set; }
    }

    [Serializable]
    public class TextToSpeechRequest
    {
        [JsonProperty("model")]
        public string model { get; set; }

        [JsonProperty("voice")]
        public string voice { get; set; }

        [JsonProperty("speed")]
        public float speed { get; set; }

        [JsonProperty("input")]
        public string input { get; set; }

        [JsonProperty("instructions", NullValueHandling = NullValueHandling.Ignore)]
        public string instructions { get; set; }

        [JsonProperty("response_format", NullValueHandling = NullValueHandling.Ignore)]
        public string response_format { get; set; }
    }
}