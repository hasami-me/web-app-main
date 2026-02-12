using Serilog;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using MaintenanceWebApi.Configuration;
using MaintenanceWebApi.Services;
using MaintenanceWebApi.Data;
using MaintenanceWebApi.Middleware;

// ADD these (adjust namespaces to match where you placed them)
using MaintenanceWebApi.Tenancy;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog for logging
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("logs/app-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

// Add services to the container
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();
builder.Services.AddScoped<IInventoryStockService, InventoryStockService>();


// -----------------------
// Tenancy (scoped)
// -----------------------
builder.Services.AddScoped<ITenantContext, TenantContext>();

// Configure Entity Framework Core with PostgreSQL
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"))
);

// Register configuration classes
builder.Services.Configure<AppSettings>(builder.Configuration.GetSection("AppSettings"));
builder.Services.Configure<TelegramSettings>(builder.Configuration.GetSection("TelegramSettings"));
builder.Services.Configure<N8nSettings>(builder.Configuration.GetSection("N8nSettings"));
builder.Services.Configure<SmsSettings>(builder.Configuration.GetSection("SmsSettings"));
builder.Services.Configure<SlaSettings>(builder.Configuration.GetSection("SlaSettings"));

// Register services
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<MaintenanceService>();
builder.Services.AddScoped<TelegramService>();
builder.Services.AddScoped<SmsService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<AdminService>();

// Configure Cookie Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "MaintenanceApp.Auth";

        // IMPORTANT: With tenancy, login path normally includes tenantSlug.
        // This is only a fallback. Your controllers should redirect properly with tenantSlug.
        options.LoginPath = "/default/account/login";

        options.AccessDeniedPath = "/api/auth/access-denied";
        options.ExpireTimeSpan = TimeSpan.FromHours(24);
        options.SlidingExpiration = true;

        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });

builder.Services.AddAuthorization();

// Configure CORS - Allow network access
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowNetworkAccess", policy =>
    {
        policy.SetIsOriginAllowed(origin =>
        {
            // Allow localhost and network IPs
            var uri = new Uri(origin);
            return uri.Host == "localhost" ||
                   uri.Host == "127.0.0.1" ||
                   uri.Host == Environment.MachineName ||
                   IsPrivateNetwork(uri.Host);
        })
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials();
    });
});

// Helper method to check if IP is in private network
static bool IsPrivateNetwork(string host)
{
    try
    {
        var ip = System.Net.Dns.GetHostAddresses(host)
            .FirstOrDefault(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);
        if (ip == null) return false;

        var bytes = ip.GetAddressBytes();
        return (bytes[0] == 10) ||
               (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) ||
               (bytes[0] == 192 && bytes[1] == 168);
    }
    catch
    {
        return false;
    }
}

// Add Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Maintenance Service API", Version = "v1" });
    c.AddSecurityDefinition("cookieAuth", new()
    {
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "cookie",
        Name = ".AspNetCore.Identity.Application",
        In = Microsoft.OpenApi.Models.ParameterLocation.Cookie,
        Description = "Cookie Authentication"
    });
    c.AddSecurityRequirement(new()
    {
        {
            new()
            {
                Reference = new() { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "cookieAuth" }
            },
            Array.Empty<string>()
        }
    });
});

// Configure Kestrel
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5220);
    options.ListenAnyIP(5001, listenOptions =>
    {
        listenOptions.UseHttps();
    });
});

var app = builder.Build();

// Initialize Database
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    try
    {
        context.Database.Migrate();

        // Create default admin user if not exists
        var authService = scope.ServiceProvider.GetRequiredService<AuthService>();
        await authService.CreateAdminUserIfNotExists();

        Log.Information("Database initialized successfully");
    }
    catch (Exception ex)
    {
        Log.Error(ex, "An error occurred while initializing the database");
    }
}

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseStaticFiles();
app.UseRouting();

// Always use CORS for network access
app.UseCors("AllowNetworkAccess");

app.UseSerilogRequestLogging();

// Global exception handling middleware (keep it early so it catches downstream)
app.UseMiddleware<ExceptionHandlingMiddleware>();

// IMPORTANT ORDER:
// 1) Authenticate user
// 2) Resolve tenant (needs auth info to detect SuperAdmin bypass)
// 3) Authorize
app.UseAuthentication();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseAuthorization();


// Health check endpoint (no tenant required)
app.MapGet("/health", () => Results.Ok(new { status = "Healthy", timestamp = DateTime.UtcNow }));

// SuperAdmin area (no tenant slug required)
app.MapControllerRoute(
    name: "superadmin",
    pattern: "sa/{controller=Tenants}/{action=Index}/{id?}"
);

// Tenant MVC routes (tenantSlug required)
app.MapControllerRoute(
    name: "tenant",
    pattern: "{tenantSlug}/{controller:regex(^(?!requests$)(?!account$)(?!admin$)(?!dashboard$)(?!sa$).+)=Home}/{action=Index}/{id?}"
);


// API controllers (these will still work; if you want tenant in API URLs,
// you�ll add [Route("{tenantSlug}/api/...")] on those controllers)
app.MapControllers();

// Razor pages (if you use them under /Pages)
app.MapRazorPages();

app.Run();

// Make Program class accessible for testing
public partial class Program { }
