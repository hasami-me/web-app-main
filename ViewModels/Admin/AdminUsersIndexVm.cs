namespace MaintenanceWebApi.ViewModels.Admin
{
    public class AdminUsersIndexVm
    {
        public string? Q { get; set; }
        public string? Role { get; set; }

        public List<string> RoleOptions { get; set; } = new();
        public List<AdminUserRowVm> Users { get; set; } = new();
    }
}
