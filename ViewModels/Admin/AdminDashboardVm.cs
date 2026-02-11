namespace MaintenanceWebApi.ViewModels.Admin
{
    public class AdminDashboardVm
    {
        public int TotalRequests { get; set; }
        public int OpenRequests { get; set; }
        public int ClosedRequests { get; set; }

        public Dictionary<string, int> ByStatus { get; set; } = new();
        public Dictionary<string, int> ByPriority { get; set; } = new();
        public Dictionary<string, int> ByCategory { get; set; } = new();

        // Aging buckets (days)
        public int Age0to2 { get; set; }
        public int Age3to7 { get; set; }
        public int Age8to30 { get; set; }
        public int Age31Plus { get; set; }

        public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
    }
}
