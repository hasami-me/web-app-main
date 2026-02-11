using System.ComponentModel.DataAnnotations;

namespace MaintenanceWebApi.ViewModels.Admin
{
    public class UpdateUserRoleVm
    {
        [Required]
        public string Role { get; set; } = "";
    }
}
