using System.ComponentModel.DataAnnotations;

namespace MaintenanceWebApi.ViewModels.Admin
{
    public class CreateUserVm
    {
        [Required, MaxLength(100)]
        public string FullName { get; set; } = "";

        [Required, EmailAddress, MaxLength(255)]
        public string Email { get; set; } = "";

        [Required, MinLength(6)]
        public string Password { get; set; } = "";

        [Required]
        public string Role { get; set; } = "User";

        public bool IsActive { get; set; } = true;

        public List<string> RoleOptions { get; set; } = new();
    }
}
