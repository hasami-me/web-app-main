namespace MaintenanceWebApi.ViewModels.Requests
{
    public class RequestListItemVm
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Category { get; set; } = "";
        public string Priority { get; set; } = "";
        public string Status { get; set; } = "";
        public string? Location { get; set; }
        public string? RequestedBy { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
