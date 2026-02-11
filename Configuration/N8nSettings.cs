namespace MaintenanceWebApi.Configuration;

/// <summary>
/// n8n workflow automation settings
/// </summary>
public class N8nSettings
{
    public string WebhookUrl { get; set; } = string.Empty;
    public bool Enabled { get; set; } = false;
    public string? ApiKey { get; set; }
}

