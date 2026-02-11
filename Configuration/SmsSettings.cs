namespace MaintenanceWebApi.Configuration;

/// <summary>
/// SMS notification settings (currently Termii)
/// </summary>
public class SmsSettings
{
    public string Provider { get; set; } = "Termii";
    public bool EnableNotifications { get; set; } = false;

    // Termii credentials
    public string ApiKey { get; set; } = "";
    public string SenderId { get; set; } = "MAINTENANCE";
    public string BaseUrl { get; set; } = "https://api.ng.termii.com/api";

    // Event toggles
    public bool NotifyOnNewRequest { get; set; } = true;
    public bool NotifyOnStatusUpdate { get; set; } = true;
    public bool NotifyRequesterOnCompletion { get; set; } = true;
}
