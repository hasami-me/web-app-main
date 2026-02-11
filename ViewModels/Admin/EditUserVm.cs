using System.ComponentModel.DataAnnotations;

namespace MaintenanceWebApi.ViewModels.Admin
{
    public class EditUserVm
    {
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string FullName { get; set; } = "";

        [Required, EmailAddress, MaxLength(255)]
        public string Email { get; set; } = "";

        [Required]
        public string Role { get; set; } = "User";

        public bool IsActive { get; set; }

        [MinLength(6)]
        public string? NewPassword { get; set; }

        public List<string> RoleOptions { get; set; } = new();
    }
}
