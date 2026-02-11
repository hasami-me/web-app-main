using MaintenanceWebApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaintenanceWebApi.Controllers;

/// <summary>
/// Controller for webhook endpoints (n8n integration)
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class WebhookController : ControllerBase
{
    private readonly MaintenanceService _maintenanceService;
    private readonly NotificationService _notificationService;
    private readonly ILogger<WebhookController> _logger;

    public WebhookController(
        MaintenanceService maintenanceService,
        NotificationService notificationService,
        ILogger<WebhookController> logger)
    {
        _maintenanceService = maintenanceService;
        _notificationService = notificationService;
        _logger = logger;
    }

    /// <summary>
    /// Webhook for new maintenance requests (triggered by n8n)
    /// </summary>
    [HttpPost("new-request")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> NewRequestWebhook([FromBody] WebhookPayload payload)
    {
        _logger.LogInformation("New request webhook received for Request {RequestId}", payload.RequestId);
        
        // Process the webhook payload
        // This can be used to trigger additional n8n workflows
        
        return Ok(new { 
            success = true, 
            message = "Webhook received",
            requestId = payload.RequestId,
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Webhook for status updates (triggered by n8n)
    /// </summary>
    [HttpPost("status-update")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> StatusUpdateWebhook([FromBody] WebhookPayload payload)
    {
        _logger.LogInformation("Status update webhook received for Request {RequestId}", payload.RequestId);
        
        // Process the status update
        
        return Ok(new { 
            success = true, 
            message = "Status update webhook received",
            requestId = payload.RequestId,
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Webhook to log notifications sent via n8n
    /// </summary>
    [HttpPost("notification-log")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> NotificationLogWebhook([FromBody] NotificationWebhookPayload payload)
    {
        _logger.LogInformation("Notification log webhook received for Request {RequestId}", payload.RequestId);
        
        // Log the notification in the database
        await _notificationService.SendCustomNotificationAsync(
            payload.RequestId,
            payload.Subject ?? "Notification",
            payload.Message,
            payload.Channel ?? "Telegram"
        );

        return Ok(new { 
            success = true, 
            message = "Notification logged",
            requestId = payload.RequestId,
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Test webhook endpoint
    /// </summary>
    [HttpGet("test")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult TestWebhook()
    {
        return Ok(new { 
            success = true, 
            message = "Webhook endpoint is working",
            timestamp = DateTime.UtcNow
        });
    }
}

/// <summary>
/// Generic webhook payload
/// </summary>
public class WebhookPayload
{
    public int? RequestId { get; set; }
    public string? TriggerType { get; set; }
    public string? Title { get; set; }
    public string? Category { get; set; }
    public string? Priority { get; set; }
    public string? Status { get; set; }
    public string? Description { get; set; }
    public string? Location { get; set; }
    public int? UserId { get; set; }
    public DateTime? Timestamp { get; set; }
}

/// <summary>
/// Notification webhook payload
/// </summary>
public class NotificationWebhookPayload
{
    public int? RequestId { get; set; }
    public string? Subject { get; set; }
    public string? Message { get; set; }
    public string? Channel { get; set; }
    public string? Recipient { get; set; }
    public string? ExternalId { get; set; }
    public bool? Success { get; set; }
    public string? ErrorMessage { get; set; }
}

