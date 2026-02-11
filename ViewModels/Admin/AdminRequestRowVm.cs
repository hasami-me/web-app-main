namespace MaintenanceWebApi.ViewModels.Admin
{
    public class AdminRequestRowVm
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Category { get; set; } = "";
        public string Priority { get; set; } = "";
        public string Status { get; set; } = "";
        public string? Location { get; set; }
        public string? RequestedBy { get; set; }
        public string? AssignedTo { get; set; }
        public int? AssignedToUserId { get; set; }
        public DateTime CreatedAt { get; set; }

        public string? TenantName { get; set; }
    }
}
