namespace MaintenanceWebApi.ViewModels.User;

public class UserDashboardVm
{
    public string UserName { get; set; } = "";

    // Counts
    public int TotalRequests { get; set; }
    public int OpenRequests { get; set; }
    public int CompletedRequests { get; set; }
    public int OverdueFirstResponse { get; set; }
    public int OverdueResolution { get; set; }

    // Performance
    public double AvgFirstResponseHours { get; set; }
    public double AvgResolutionHours { get; set; }

    // Quality
    public double AvgRating { get; set; }
    public double FeedbackRatePercent { get; set; }

    public List<UserRequestRowVm> RecentRequests { get; set; } = new();
}

public class UserRequestRowVm
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Priority { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
