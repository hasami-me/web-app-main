using MaintenanceWebApi.Models.DTOs.Maintenance;
using MaintenanceWebApi.Models.Entities;
using MaintenanceWebApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaintenanceWebApi.Controllers;

/// <summary>
/// Controller for maintenance request operations
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MaintenanceController : ControllerBase
{
    private readonly MaintenanceService _maintenanceService;
    private readonly ILogger<MaintenanceController> _logger;

    public MaintenanceController(MaintenanceService maintenanceService, ILogger<MaintenanceController> logger)
    {
        _maintenanceService = maintenanceService;
        _logger = logger;
    }

    /// <summary>
    /// Create a new maintenance request
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(MaintenanceRequest), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateRequest([FromBody] CreateMaintenanceRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new { success = false, message = "Invalid request data" });
        }

        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier) ?? User.FindFirst("userId");
        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
        {
            return Unauthorized();
        }

        var result = await _maintenanceService.CreateRequestAsync(userId, request);
        
        if (result.Success)
        {
            return CreatedAtAction(nameof(GetRequest), new { id = result.Request!.Id }, new
            {
                success = true,
                message = result.Message,
                request = result.Request
            });
        }

        return BadRequest(new { success = false, message = result.Message });
    }

    /// <summary>
    /// Get all maintenance requests (with filters - admin only)
    /// </summary>
    [HttpGet]
    [Authorize(Roles = UserRole.Admin)]
    [ProducesResponseType(typeof(MaintenanceRequestListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAllRequests([FromQuery] MaintenanceRequestFilter filter)
    {
        var result = await _maintenanceService.GetAllRequestsAsync(filter);
        return Ok(new { success = true, data = result });
    }

    /// <summary>
    /// Get user's own requests
    /// </summary>
    [HttpGet("my-requests")]
    [ProducesResponseType(typeof(List<MaintenanceRequestResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyRequests()
    {
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier) ?? User.FindFirst("userId");
        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
        {
            return Unauthorized();
        }

        var requests = await _maintenanceService.GetUserRequestsAsync(userId);
        return Ok(new { success = true, data = requests });
    }

    /// <summary>
    /// Get a specific maintenance request
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(MaintenanceRequestResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRequest(int id)
    {
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier) ?? User.FindFirst("userId");
        var roleClaim = User.FindFirst("role");
        
        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
        {
            return Unauthorized();
        }

        var request = await _maintenanceService.GetRequestByIdAsync(id);
        if (request == null)
        {
            return NotFound(new { success = false, message = "Request not found" });
        }

        // Check if user has access to this request
        var isAdmin = User.IsInRole(UserRole.Admin);

        if (!isAdmin && request.UserId != userId)
            return Forbid();

        return Ok(new { success = true, data = request });
    }

    /// <summary>
    /// Update a maintenance request (user can only update their own requests if pending)
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateRequest(int id, [FromBody] UpdateMaintenanceRequest request)
    {
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier) ?? User.FindFirst("userId");
        var roleClaim = User.FindFirst("role");
        
        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
        {
            return Unauthorized();
        }

        var existingRequest = await _maintenanceService.GetRequestByIdAsync(id);
        if (existingRequest == null)
        {
            return NotFound(new { success = false, message = "Request not found" });
        }
        var isAdmin = User.IsInRole(UserRole.Admin);

        if (!isAdmin && existingRequest.UserId != userId)
            return Forbid();

        var result = await _maintenanceService.UpdateRequestAsync(id, request, userId);
        return Ok(new { success = result.Success, message = result.Message });
    }

    /// <summary>
    /// Cancel a maintenance request
    /// </summary>
    [HttpPost("{id}/cancel")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CancelRequest(int id)
    {
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier) ?? User.FindFirst("userId");
        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
        {
            return Unauthorized();
        }

        var result = await _maintenanceService.CancelRequestAsync(id, userId);
        
        if (result.Success)
        {
            return Ok(new { success = true, message = result.Message });
        }

        return BadRequest(new { success = false, message = result.Message });
    }

    /// <summary>
    /// Submit feedback for a completed request
    /// </summary>
    [HttpPost("{id}/feedback")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SubmitFeedback(int id, [FromBody] SubmitFeedbackRequest request)
    {
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier) ?? User.FindFirst("userId");
        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
        {
            return Unauthorized();
        }

        var isAdmin = User.IsInRole(UserRole.Admin);
        var result = await _maintenanceService.SubmitFeedbackAsync(id, userId, isAdmin, request);
        return Ok(new { success = result.Success, message = result.Message });
    }
}

