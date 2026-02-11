namespace MaintenanceWebApi.ViewModels.Admin
{
    public class AdminRequestDetailsVm
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public string Category { get; set; } = "";
        public string Priority { get; set; } = "";
        public string Status { get; set; } = "";
        public string? Location { get; set; }
        public string? ImageUrl { get; set; }
        public string? RequestedBy { get; set; }
        public string? AssignedTo { get; set; }
        public int? AssignedToUserId { get; set; }
        public DateTime CreatedAt { get; set; }

        public List<string> StatusOptions { get; set; } = new();
        public List<AdminUserOptionVm> AssignableUsers { get; set; } = new();

        public List<ActivityRowVm> Timeline { get; set; } = new();

        public string NewStatus { get; set; } = "";
        public int? NewAssignedToUserId { get; set; }
        public string NoteMessage { get; set; } = "";
    }

    public class ActivityRowVm
    {
        public int Id { get; set; }
        public string Type { get; set; } = "";
        public string Message { get; set; } = "";
        public string? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
