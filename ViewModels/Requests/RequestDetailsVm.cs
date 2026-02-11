using System.ComponentModel.DataAnnotations;

namespace MaintenanceWebApi.ViewModels.Requests
{
    public class RequestDetailsVm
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
        public DateTime CreatedAt { get; set; }

        // Feedback (user)
        public int? Rating { get; set; }
        public string? Feedback { get; set; }
        public bool CanSubmitFeedback { get; set; } = false;

        // For feedback form
        [Range(1, 5)]
        public int FeedbackRating { get; set; } = 5;

        [MaxLength(1000)]
        public string? FeedbackText { get; set; }

        // For status update form
        [Required]
        public string NewStatus { get; set; } = "";

        public List<string> StatusOptions { get; set; } = new();
    }


    public class UpdateStatusVm
    {
        [Required]
        public string NewStatus { get; set; } = "";
    }

}
