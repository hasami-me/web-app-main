namespace MaintenanceWebApi.ViewModels.Admin
{
    public class AdminRequestsIndexVm
    {
        public string? Q { get; set; }
        public string? Status { get; set; }
        public string? Priority { get; set; }
        public string? Category { get; set; }

        public List<string> StatusOptions { get; set; } = new();
        public List<string> PriorityOptions { get; set; } = new();
        public List<string> CategoryOptions { get; set; } = new();

        public List<AdminUserOptionVm> AssignableUsers { get; set; } = new();
        public List<AdminRequestRowVm> Requests { get; set; } = new();
    }
}
