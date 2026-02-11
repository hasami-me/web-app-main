using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using MaintenanceWebApi.Configuration;

namespace MaintenanceWebApi.Services;

/// <summary>
/// Service for sending SMS notifications. Currently supports Termii.
/// </summary>
public class SmsService
{
    private readonly SmsSettings _settings;
    private readonly ILogger<SmsService> _logger;
    private readonly HttpClient _httpClient;

    public SmsService(IOptions<SmsSettings> settings, ILogger<SmsService> logger)
    {
        _settings = settings.Value;
        _logger = logger;

        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(10)
        };
    }

    public bool IsEnabled => _settings.EnableNotifications;

    /// <summary>
    /// Send an SMS message to a single phone number (E.164 or local, depending on provider).
    /// </summary>
    public async Task<bool> SendAsync(string phoneNumber, string message)
    {
        if (!IsEnabled)
        {
            _logger.LogDebug("SMS notifications are disabled");
            return false;
        }

        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            _logger.LogWarning("SMS phone number is empty. Message skipped.");
            return false;
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            _logger.LogWarning("SMS message is empty. Skipped.");
            return false;
        }

        try
        {
            if (!string.Equals(_settings.Provider, "Termii", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogError("Unsupported SMS provider: {Provider}", _settings.Provider);
                return false;
            }

            // Termii Messaging API: POST /sms/send
            // Docs: https://developers.termii.com/messaging-api
            var url = $"{_settings.BaseUrl.TrimEnd('/')}/sms/send";

            var payload = new
            {
                to = phoneNumber,
                from = _settings.SenderId,
                sms = message,
                type = "plain",
                api_key = _settings.ApiKey,
                channel = "generic"
            };

            var json = JsonSerializer.Serialize(payload);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var resp = await _httpClient.PostAsync(url, content);
            var body = await resp.Content.ReadAsStringAsync();

            if (!resp.IsSuccessStatusCode)
            {
                _logger.LogError("Termii SMS failed. Status {Status}. Body: {Body}", (int)resp.StatusCode, body);
                return false;
            }

            _logger.LogInformation("SMS sent to {PhoneNumber}", phoneNumber);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending SMS to {PhoneNumber}", phoneNumber);
            return false;
        }
    }

    public async Task<int> SendManyAsync(IEnumerable<string> phoneNumbers, string message)
    {
        var sent = 0;
        foreach (var phone in phoneNumbers.Distinct().Where(p => !string.IsNullOrWhiteSpace(p)))
        {
            if (await SendAsync(phone, message))
                sent++;
        }
        return sent;
    }
}
