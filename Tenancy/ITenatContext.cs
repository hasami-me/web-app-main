namespace MaintenanceWebApi.Tenancy
{
    public interface ITenantContext
    {
        int TenantId { get; }
        string? TenantSlug { get; }
        bool IsSuperAdmin { get; }
        void Set(int tenantId, string? slug, bool isSuperAdmin);
    }
}
