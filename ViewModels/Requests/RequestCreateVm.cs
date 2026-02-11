using System.ComponentModel.DataAnnotations;

namespace MaintenanceWebApi.ViewModels.Requests
{
    public class RequestCreateVm
    {
        [Required, MaxLength(500)]
        public string Title { get; set; } = "";

        [Required]
        public string Category { get; set; } = "";

        [Required]
        public string Priority { get; set; } = "Medium";

        [MaxLength(255)]
        public string? Location { get; set; }

        [Required]
        public string Description { get; set; } = "";

        [MaxLength(500)]
        public string? ImageUrl { get; set; }
    }
}
