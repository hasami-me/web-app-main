using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using MaintenanceWebApi.Configuration;

namespace MaintenanceWebApi.Services;

/// <summary>
/// Service for sending Telegram notifications
/// </summary>
public class TelegramService
{
    private readonly TelegramSettings _settings;
    private readonly ILogger<TelegramService> _logger;
    private readonly HttpClient _httpClient;

    public TelegramService(
        IOptions<TelegramSettings> settings,
        ILogger<TelegramService> logger)
    {
        _settings = settings.Value;
        _logger = logger;
        _httpClient = new HttpClient();
        _httpClient.Timeout = TimeSpan.FromSeconds(10);
    }

    /// <summary>
    /// Send a message to Telegram
    /// </summary>
    public async Task<bool> SendMessageAsync(string message)
    {
        if (!_settings.EnableNotifications)
        {
            _logger.LogDebug("Telegram notifications are disabled");
            return false;
        }

        if (string.IsNullOrEmpty(_settings.BotToken) || string.IsNullOrEmpty(_settings.ChatId))
        {
            _logger.LogWarning("Telegram bot token or chat ID is not configured");
            return false;
        }

        try
        {
            var url = $"https://api.telegram.org/bot{_settings.BotToken}/sendMessage";
            
            var payload = new
            {
                chat_id = _settings.ChatId,
                text = message,
                parse_mode = "Markdown",
                disable_web_page_preview = true
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(url, content);
            
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Telegram message sent successfully");
                return true;
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Telegram API returned {StatusCode}: {Content}", 
                    response.StatusCode, errorContent);
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending Telegram message");
            return false;
        }
    }

    /// <summary>
    /// Send a message to a specific chat
    /// </summary>
    public async Task<bool> SendMessageToChatAsync(string chatId, string message)
    {
        if (string.IsNullOrEmpty(_settings.BotToken))
        {
            _logger.LogWarning("Telegram bot token is not configured");
            return false;
        }

        try
        {
            var url = $"https://api.telegram.org/bot{_settings.BotToken}/sendMessage";
            
            var payload = new
            {
                chat_id = chatId,
                text = message,
                parse_mode = "Markdown",
                disable_web_page_preview = true
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(url, content);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending Telegram message to chat {ChatId}", chatId);
            return false;
        }
    }

    /// <summary>
    /// Send a photo to Telegram
    /// </summary>
    public async Task<bool> SendPhotoAsync(string photoUrl, string caption)
    {
        if (!_settings.EnableNotifications)
        {
            return false;
        }

        if (string.IsNullOrEmpty(_settings.BotToken) || string.IsNullOrEmpty(_settings.ChatId))
        {
            _logger.LogWarning("Telegram bot token or chat ID is not configured");
            return false;
        }

        try
        {
            var url = $"https://api.telegram.org/bot{_settings.BotToken}/sendPhoto";
            
            var payload = new
            {
                chat_id = _settings.ChatId,
                photo = photoUrl,
                caption,
                parse_mode = "Markdown"
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(url, content);
            
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Telegram photo sent successfully");
                return true;
            }
            
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending Telegram photo");
            return false;
        }
    }

    /// <summary>
    /// Check if Telegram is properly configured
    /// </summary>
    public bool IsConfigured()
    {
        return !string.IsNullOrEmpty(_settings.BotToken) && 
               !string.IsNullOrEmpty(_settings.ChatId) && 
               _settings.EnableNotifications;
    }

    /// <summary>
    /// Get bot info
    /// </summary>
    public async Task<(bool Success, string? BotName, string? ErrorMessage)> GetBotInfoAsync()
    {
        if (string.IsNullOrEmpty(_settings.BotToken))
        {
            return (false, null, "Bot token is not configured");
        }

        try
        {
            var url = $"https://api.telegram.org/bot{_settings.BotToken}/getMe";
            var response = await _httpClient.GetAsync(url);
            
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var doc = JsonDocument.Parse(json);
                var result = doc.RootElement.GetProperty("result");
                var botName = result.GetProperty("first_name").GetString();
                return (true, botName, null);
            }
            else
            {
                return (false, null, $"API returned {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            return (false, null, ex.Message);
        }
    }
}

