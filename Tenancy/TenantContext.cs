namespace MaintenanceWebApi.Tenancy
{
    public class TenantContext : ITenantContext
    {
        public int TenantId { get; private set; } = -1;
        public string? TenantSlug { get; private set; }
        public bool IsSuperAdmin { get; private set; }

        public void Set(int tenantId, string? slug, bool isSuperAdmin)
        {
            TenantId = tenantId;
            TenantSlug = slug;
            IsSuperAdmin = isSuperAdmin;
        }
    }
}
