using MaintenanceWebApi.Data;
using MaintenanceWebApi.Models;
using MaintenanceWebApi.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Claims;

namespace MaintenanceWebApi.Middleware
{
    public class TenantResolutionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IMemoryCache _cache;

        public TenantResolutionMiddleware(RequestDelegate next, IMemoryCache cache)
        {
            _next = next;
            _cache = cache;
        }

        public async Task InvokeAsync(HttpContext context, ApplicationDbContext db, ITenantContext tenantContext)
        {
            var path = context.Request.Path.Value?.ToLowerInvariant() ?? string.Empty;

            var isSuperAdmin =
                context.User?.IsInRole("SuperAdmin") == true ||
                context.User?.Claims.Any(c => c.Type == ClaimTypes.Role && c.Value == "SuperAdmin") == true;

            // ✅ Exclude public + non-tenant routes (and static files)
            if (path.StartsWith("/account/login") ||
                path.StartsWith("/account/logout") ||
                path.StartsWith("/sa") ||
                path.StartsWith("/health") ||
                path.StartsWith("/swagger") ||
                path.StartsWith("/api") ||
                path.StartsWith("/css") ||
                path.StartsWith("/js") ||
                path.StartsWith("/lib") ||
                path.StartsWith("/images") ||
                path.StartsWith("/favicon"))
            {
                tenantContext.Set(-1, null, isSuperAdmin);
                await _next(context);
                return;
            }

            // ✅ Extract tenant slug from /{tenantSlug}/...
            var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length == 0)
            {
                if (isSuperAdmin)
                {
                    context.Response.Redirect("/sa/tenants");
                    return;
                }

                context.Response.StatusCode = StatusCodes.Status404NotFound;
                await context.Response.WriteAsync("Tenant not specified.");
                return;
            }

            var tenantSlug = segments[0];

            // ✅ Cache tenant lookups
            var cacheKey = $"tenant:{tenantSlug}";
            if (!_cache.TryGetValue(cacheKey, out Tenant? tenant))
            {
                tenant = await db.Tenants.AsNoTracking()
                    .FirstOrDefaultAsync(t => t.Slug == tenantSlug && t.IsActive);

                _cache.Set(cacheKey, tenant, new MemoryCacheEntryOptions
                {
                    SlidingExpiration = TimeSpan.FromMinutes(10),
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(6)
                });
            }

            if (tenant == null)
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                await context.Response.WriteAsync("Tenant not found.");
                return;
            }

            tenantContext.Set(tenant.Id, tenant.Slug, isSuperAdmin);

            context.Items["tenantId"] = tenant.Id;
            context.Items["tenantSlug"] = tenant.Slug;

            await _next(context);
        }
    }
}
