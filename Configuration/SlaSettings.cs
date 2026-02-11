using MaintenanceWebApi.Models.Entities;

namespace MaintenanceWebApi.Configuration;

/// <summary>
/// SLA thresholds used for dashboards and escalations.
/// Values are in minutes.
/// </summary>
public class SlaSettings
{
    // First response SLA
    public int CriticalFirstResponseMinutes { get; set; } = 240;   // 4h
    public int HighFirstResponseMinutes { get; set; } = 480;       // 8h
    public int MediumFirstResponseMinutes { get; set; } = 1440;    // 24h
    public int LowFirstResponseMinutes { get; set; } = 2880;       // 48h

    // Resolution SLA (defaults same as first response for now)
    public int CriticalResolutionMinutes { get; set; } = 240;
    public int HighResolutionMinutes { get; set; } = 480;
    public int MediumResolutionMinutes { get; set; } = 1440;
    public int LowResolutionMinutes { get; set; } = 2880;

    public int GetFirstResponseMinutes(string priority) => priority switch
    {
        RequestPriority.Critical => CriticalFirstResponseMinutes,
        RequestPriority.High => HighFirstResponseMinutes,
        RequestPriority.Medium => MediumFirstResponseMinutes,
        RequestPriority.Low => LowFirstResponseMinutes,
        _ => MediumFirstResponseMinutes
    };

    public int GetResolutionMinutes(string priority) => priority switch
    {
        RequestPriority.Critical => CriticalResolutionMinutes,
        RequestPriority.High => HighResolutionMinutes,
        RequestPriority.Medium => MediumResolutionMinutes,
        RequestPriority.Low => LowResolutionMinutes,
        _ => MediumResolutionMinutes
    };
}
