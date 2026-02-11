using System.ComponentModel.DataAnnotations;

namespace MaintenanceWebApi.ViewModels.SuperAdmin
{
    public class UserEditVm
    {
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string FullName { get; set; } = "";

        [Required, MaxLength(255)]
        public string Email { get; set; } = "";

        [Required, MaxLength(20)]
        public string Role { get; set; } = "";

        [Required]
        public int TenantId { get; set; }

        public bool IsActive { get; set; }

        // dropdowns
        public List<TenantOptionVm> TenantOptions { get; set; } = new();
        public List<string> RoleOptions { get; set; } = new();
    }
}