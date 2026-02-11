using Microsoft.AspNetCore.Http;

namespace MaintenanceWebApi.Helpers
{
    public static class TenantUrlExtensions
    {
        /// <summary>
        /// Prefix a relative path with the current tenant slug from HttpContext.Items["tenantSlug"].
        /// Example: Context.TenantPath("admin/requests") => "/{slug}/admin/requests"
        /// If no tenantSlug exists, returns "/" + path.
        /// </summary>
        public static string TenantPath(this HttpContext ctx, string path)
        {
            var slug = ctx.Items["tenantSlug"] as string;

            path = (path ?? "").Trim();
            path = path.TrimStart('/');

            if (string.IsNullOrWhiteSpace(slug))
                return "/" + path;

            return "/" + slug.Trim('/') + "/" + path;
        }
    }
}