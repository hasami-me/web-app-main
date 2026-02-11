using System.ComponentModel.DataAnnotations;

namespace MaintenanceWebApi.ViewModels.SuperAdmin
{
    public class TenantEditVm
    {
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(50)]
        public string Slug { get; set; } = string.Empty;

        public bool IsActive { get; set; }
    }
}