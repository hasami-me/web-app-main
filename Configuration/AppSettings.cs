namespace MaintenanceWebApi.Configuration;

/// <summary>
/// Application settings configuration
/// </summary>
public class AppSettings
{
    public string SecretKey { get; set; } = string.Empty;
    public int TokenExpirationMinutes { get; set; } = 60;
    public string SiteUrl { get; set; } = "http://localhost:5220";
}

