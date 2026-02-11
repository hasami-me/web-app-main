using System.ComponentModel.DataAnnotations;

namespace MaintenanceWebApi.ViewModels.Admin
{
    public class UpdateRequestStatusVm
    {
        [Required]
        public string NewStatus { get; set; } = "";
    }
}
