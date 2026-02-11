namespace MaintenanceWebApi.Configuration;

/// <summary>
/// Telegram bot settings configuration
/// </summary>
public class TelegramSettings
{
    public string BotToken { get; set; } = string.Empty;
    public string ChatId { get; set; } = string.Empty;
    public bool EnableNotifications { get; set; } = false;
}

