using MaintenanceWebApi.Models;
using MaintenanceWebApi.Models.Entities;
using MaintenanceWebApi.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MaintenanceWebApi.Data
{
    public class ApplicationDbContext : DbContext
    {
        // ✅ Use properties (NOT private readonly fields) for query filters
        private readonly ITenantContext _tenantContext;

        // ✅ dynamic (always up-to-date)
        public int TenantId => _tenantContext.TenantId;
        public bool IsSuperAdmin => _tenantContext.IsSuperAdmin;

        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options,
            ITenantContext tenantContext)
            : base(options)
        {
            _tenantContext = tenantContext;
        }

        public DbSet<Tenant> Tenants => Set<Tenant>();

        public DbSet<User> Users => Set<User>();
        public DbSet<MaintenanceRequest> MaintenanceRequests => Set<MaintenanceRequest>();
        public DbSet<Notification> Notifications => Set<Notification>();
        public DbSet<RequestActivity> RequestActivities => Set<RequestActivity>();

        // =========================
        // ✅ Inventory DbSets
        // =========================
        public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
        public DbSet<InventoryLocation> InventoryLocations => Set<InventoryLocation>();
        public DbSet<InventoryStock> InventoryStocks => Set<InventoryStock>();
        public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();

        // =========================
        // ✅ NEW: Request Parts Used DbSet
        // =========================
        public DbSet<RequestPartUsage> RequestPartUsages => Set<RequestPartUsage>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Existing configs
            modelBuilder.ApplyConfiguration(new UserEntityConfiguration());
            modelBuilder.ApplyConfiguration(new MaintenanceRequestEntityConfiguration());
            modelBuilder.ApplyConfiguration(new NotificationEntityConfiguration());
            modelBuilder.ApplyConfiguration(new RequestActivityEntityConfiguration());

            // Inventory configs
            modelBuilder.ApplyConfiguration(new InventoryItemEntityConfiguration());
            modelBuilder.ApplyConfiguration(new InventoryLocationEntityConfiguration());
            modelBuilder.ApplyConfiguration(new InventoryStockEntityConfiguration());
            modelBuilder.ApplyConfiguration(new InventoryMovementEntityConfiguration());

            // ✅ NEW: RequestPartUsage config
            modelBuilder.ApplyConfiguration(new RequestPartUsageEntityConfiguration());

            modelBuilder.Entity<Tenant>()
                .HasIndex(t => t.Slug)
                .IsUnique();

            // ✅ Correct multi-tenant global filters
            modelBuilder.Entity<User>()
                .HasQueryFilter(x => IsSuperAdmin || x.TenantId == TenantId);

            modelBuilder.Entity<MaintenanceRequest>()
                .HasQueryFilter(x => IsSuperAdmin || x.TenantId == TenantId);

            modelBuilder.Entity<RequestActivity>()
                .HasQueryFilter(x => IsSuperAdmin || x.TenantId == TenantId);

            modelBuilder.Entity<Notification>()
                .HasQueryFilter(x => IsSuperAdmin || x.TenantId == TenantId);

            // ✅ Inventory tenant filters
            modelBuilder.Entity<InventoryItem>()
                .HasQueryFilter(x => IsSuperAdmin || x.TenantId == TenantId);

            modelBuilder.Entity<InventoryLocation>()
                .HasQueryFilter(x => IsSuperAdmin || x.TenantId == TenantId);

            modelBuilder.Entity<InventoryStock>()
                .HasQueryFilter(x => IsSuperAdmin || x.TenantId == TenantId);

            modelBuilder.Entity<InventoryMovement>()
                .HasQueryFilter(x => IsSuperAdmin || x.TenantId == TenantId);

            // ✅ NEW: RequestPartUsage tenant filter
            modelBuilder.Entity<RequestPartUsage>()
                .HasQueryFilter(x => IsSuperAdmin || x.TenantId == TenantId);

            SeedData(modelBuilder);
        }

        private void SeedData(ModelBuilder modelBuilder)
        {
            var seededAt = new DateTime(2026, 02, 06, 0, 0, 0, DateTimeKind.Utc);

            // Use ONE shared password hash for all seeded users (easy for testing).
            var pwHash = "$2a$11$.oaC..8kzIpw3utoGjahE.l0DQvsNbzHVKRQIO6OpRFseP5aXXO.W";

            // -----------------------------
            // Tenants
            // -----------------------------
            var tenants = new[]
            {
                new Tenant { Id = 1, Name = "Baze University",     Slug = "baze-university",     IsActive = true, CreatedAt = seededAt },
                new Tenant { Id = 2, Name = "Nile University",     Slug = "nile-university",     IsActive = true, CreatedAt = seededAt },
                new Tenant { Id = 3, Name = "University of Abuja", Slug = "university-of-abuja", IsActive = true, CreatedAt = seededAt }
            };

            modelBuilder.Entity<Tenant>().HasData(tenants);

            // -----------------------------
            // Users
            // -----------------------------
            var users = new List<User>();

            // 1) Super Admin
            users.Add(new User
            {
                Id = 1,
                FullName = "System Super Admin",
                Email = "superadmin@maintenance.com",
                PasswordHash = pwHash,
                Role = UserRole.SuperAdmin,
                TenantId = 1,
                CreatedAt = seededAt,
                UpdatedAt = seededAt,
                IsActive = true
            });

            void AddUser(int id, int tenantId, string fullName, string email, string role)
            {
                users.Add(new User
                {
                    Id = id,
                    FullName = fullName,
                    Email = email,
                    PasswordHash = pwHash,
                    Role = role,
                    TenantId = tenantId,
                    CreatedAt = seededAt,
                    UpdatedAt = seededAt,
                    IsActive = true
                });
            }

            // Tenant 1: Baze University
            AddUser(2, 1, "Baze Admin", "admin@baze.com", UserRole.Admin);
            AddUser(3, 1, "Baze Staff 1", "staff1@baze.com", UserRole.Staff);
            AddUser(4, 1, "Baze Staff 2", "staff2@baze.com", UserRole.Staff);
            AddUser(5, 1, "Baze User 1", "user1@baze.com", UserRole.User);
            AddUser(6, 1, "Baze User 2", "user2@baze.com", UserRole.User);

            // Tenant 2: Nile University
            AddUser(7, 2, "Nile Admin", "admin@nile.com", UserRole.Admin);
            AddUser(8, 2, "Nile Staff 1", "staff1@nile.com", UserRole.Staff);
            AddUser(9, 2, "Nile Staff 2", "staff2@nile.com", UserRole.Staff);
            AddUser(10, 2, "Nile User 1", "user1@nile.com", UserRole.User);
            AddUser(11, 2, "Nile User 2", "user2@nile.com", UserRole.User);

            // Tenant 3: University of Abuja
            AddUser(12, 3, "UniAbuja Admin", "admin@uniabuja.com", UserRole.Admin);
            AddUser(13, 3, "UniAbuja Staff 1", "staff1@uniabuja.com", UserRole.Staff);
            AddUser(14, 3, "UniAbuja Staff 2", "staff2@uniabuja.com", UserRole.Staff);
            AddUser(15, 3, "UniAbuja User 1", "user1@uniabuja.com", UserRole.User);
            AddUser(16, 3, "UniAbuja User 2", "user2@uniabuja.com", UserRole.User);

            modelBuilder.Entity<User>().HasData(users);

            // -----------------------------
            // Sample Maintenance Requests
            // -----------------------------
            modelBuilder.Entity<MaintenanceRequest>().HasData(
                new MaintenanceRequest
                {
                    Id = 1,
                    UserId = 2,
                    Title = "Lighting Issue - Lecture Hall",
                    Description = "Lights flickering in the main lecture hall.",
                    Category = RequestCategory.Electrical,
                    Priority = RequestPriority.Medium,
                    Status = RequestStatus.Pending,
                    Location = "Baze University - Lecture Hall A",
                    TenantId = 1,
                    CreatedAt = seededAt,
                    UpdatedAt = seededAt,
                    IsActive = true
                },
                new MaintenanceRequest
                {
                    Id = 2,
                    UserId = 7,
                    Title = "Water Leak - Restroom",
                    Description = "Water leaking under the sink in the restroom.",
                    Category = RequestCategory.Plumbing,
                    Priority = RequestPriority.High,
                    Status = RequestStatus.Pending,
                    Location = "Nile University - Admin Block Restroom",
                    TenantId = 2,
                    CreatedAt = seededAt,
                    UpdatedAt = seededAt,
                    IsActive = true
                },
                new MaintenanceRequest
                {
                    Id = 3,
                    UserId = 12,
                    Title = "AC Not Cooling",
                    Description = "Air conditioner not cooling in staff office.",
                    Category = RequestCategory.HVAC,
                    Priority = RequestPriority.Medium,
                    Status = RequestStatus.Pending,
                    Location = "University of Abuja - Staff Office 2",
                    TenantId = 3,
                    CreatedAt = seededAt,
                    UpdatedAt = seededAt,
                    IsActive = true
                }
            );

            // Note: You can seed InventoryItems/Locations/Stocks here if you want demo data.
        }

        /// <summary>
        /// Entity configuration for User
        /// </summary>
        public class UserEntityConfiguration : IEntityTypeConfiguration<User>
        {
            public void Configure(EntityTypeBuilder<User> builder)
            {
                builder.ToTable("Users");

                builder.HasKey(u => u.Id);

                builder.HasIndex(u => u.Email).IsUnique();

                builder.Property(u => u.FullName)
                    .IsRequired()
                    .HasMaxLength(100);

                builder.Property(u => u.Email)
                    .IsRequired()
                    .HasMaxLength(255);

                builder.Property(u => u.PasswordHash)
                    .IsRequired()
                    .HasMaxLength(255);

                builder.Property(u => u.Role)
                    .IsRequired()
                    .HasMaxLength(20)
                    .HasDefaultValue(UserRole.User);

                builder.Property(u => u.PhoneNumber)
                    .HasMaxLength(20);

                builder.Property(u => u.Address)
                    .HasMaxLength(500);

                // Relationships
                builder.HasMany(u => u.MaintenanceRequests)
                    .WithOne(r => r.User)
                    .HasForeignKey(r => r.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            }
        }

        /// <summary>
        /// Entity configuration for MaintenanceRequest
        /// </summary>
        public class MaintenanceRequestEntityConfiguration : IEntityTypeConfiguration<MaintenanceRequest>
        {
            public void Configure(EntityTypeBuilder<MaintenanceRequest> builder)
            {
                builder.ToTable("MaintenanceRequests");

                builder.HasKey(r => r.Id);

                builder.Property(r => r.Title)
                    .IsRequired()
                    .HasMaxLength(500);

                builder.Property(r => r.Description)
                    .IsRequired()
                    .HasColumnType("TEXT");

                builder.Property(r => r.Category)
                    .IsRequired()
                    .HasMaxLength(100);

                builder.Property(r => r.Priority)
                    .IsRequired()
                    .HasMaxLength(20)
                    .HasDefaultValue(RequestPriority.Medium);

                builder.Property(r => r.Status)
                    .IsRequired()
                    .HasMaxLength(20)
                    .HasDefaultValue(RequestStatus.Pending);

                builder.Property(r => r.Location)
                    .HasMaxLength(255);

                builder.Property(r => r.ImageUrl)
                    .HasMaxLength(500);

                builder.Property(r => r.Notes)
                    .HasMaxLength(1000);

                builder.Property(r => r.Feedback)
                    .HasMaxLength(1000);

                // Relationships
                builder.HasOne(r => r.User)
                    .WithMany(u => u.MaintenanceRequests)
                    .HasForeignKey(r => r.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                builder.HasOne(r => r.AssignedToUser)
                    .WithMany()
                    .HasForeignKey(r => r.AssignedToUserId)
                    .OnDelete(DeleteBehavior.SetNull);

                // Indexes for common queries
                builder.HasIndex(r => r.UserId);
                builder.HasIndex(r => r.Status);
                builder.HasIndex(r => r.Priority);
                builder.HasIndex(r => r.Category);
                builder.HasIndex(r => r.CreatedAt);
            }
        }

        /// <summary>
        /// Entity configuration for Notification
        /// </summary>
        public class NotificationEntityConfiguration : IEntityTypeConfiguration<Notification>
        {
            public void Configure(EntityTypeBuilder<Notification> builder)
            {
                builder.ToTable("Notifications");

                builder.HasKey(n => n.Id);

                builder.Property(n => n.Subject)
                    .IsRequired()
                    .HasMaxLength(255);

                builder.Property(n => n.Message)
                    .IsRequired()
                    .HasColumnType("TEXT");

                builder.Property(n => n.Channel)
                    .IsRequired()
                    .HasMaxLength(50)
                    .HasDefaultValue(NotificationChannel.Telegram);

                builder.Property(n => n.Status)
                    .IsRequired()
                    .HasMaxLength(20)
                    .HasDefaultValue(NotificationStatus.Pending);

                builder.Property(n => n.Recipient)
                    .HasMaxLength(500);

                builder.Property(n => n.ErrorMessage)
                    .HasMaxLength(1000);

                builder.Property(n => n.ExternalId)
                    .HasMaxLength(100);

                // Relationships
                builder.HasOne(n => n.MaintenanceRequest)
                    .WithMany()
                    .HasForeignKey(n => n.MaintenanceRequestId)
                    .OnDelete(DeleteBehavior.SetNull);

                builder.HasOne(n => n.User)
                    .WithMany()
                    .HasForeignKey(n => n.UserId)
                    .OnDelete(DeleteBehavior.SetNull);

                // Indexes
                builder.HasIndex(n => n.MaintenanceRequestId);
                builder.HasIndex(n => n.UserId);
                builder.HasIndex(n => n.Status);
                builder.HasIndex(n => n.Channel);
            }
        }

        /// <summary>
        /// Entity configuration for RequestActivity
        /// </summary>
        public class RequestActivityEntityConfiguration : IEntityTypeConfiguration<RequestActivity>
        {
            public void Configure(EntityTypeBuilder<RequestActivity> builder)
            {
                builder.ToTable("RequestActivities");

                builder.HasKey(x => x.Id);

                builder.Property(x => x.Type)
                    .IsRequired()
                    .HasMaxLength(50);

                builder.Property(x => x.Message)
                    .IsRequired()
                    .HasColumnType("TEXT");

                builder.Property(x => x.CreatedAt)
                    .IsRequired();

                builder.HasIndex(x => x.MaintenanceRequestId);
                builder.HasIndex(x => x.CreatedAt);

                builder.HasOne(x => x.MaintenanceRequest)
                    .WithMany() // keep simple (no collection needed)
                    .HasForeignKey(x => x.MaintenanceRequestId)
                    .OnDelete(DeleteBehavior.Cascade);

                builder.HasOne(x => x.CreatedByUser)
                    .WithMany()
                    .HasForeignKey(x => x.CreatedByUserId)
                    .OnDelete(DeleteBehavior.SetNull);
            }
        }

        // =========================================================
        // ✅ Inventory entity configurations
        // =========================================================

        public class InventoryItemEntityConfiguration : IEntityTypeConfiguration<InventoryItem>
        {
            public void Configure(EntityTypeBuilder<InventoryItem> builder)
            {
                builder.ToTable("InventoryItems");

                builder.HasKey(x => x.Id);

                builder.Property(x => x.Name)
                    .IsRequired()
                    .HasMaxLength(150);

                builder.Property(x => x.Sku)
                    .HasMaxLength(50);

                builder.Property(x => x.Category)
                    .HasMaxLength(100);

                builder.Property(x => x.Unit)
                    .IsRequired()
                    .HasMaxLength(20);

                builder.HasIndex(x => new { x.TenantId, x.Name });
                builder.HasIndex(x => new { x.TenantId, x.Sku });
            }
        }

        public class InventoryLocationEntityConfiguration : IEntityTypeConfiguration<InventoryLocation>
        {
            public void Configure(EntityTypeBuilder<InventoryLocation> builder)
            {
                builder.ToTable("InventoryLocations");

                builder.HasKey(x => x.Id);

                builder.Property(x => x.Name)
                    .IsRequired()
                    .HasMaxLength(150);

                builder.Property(x => x.Code)
                    .HasMaxLength(50);

                builder.Property(x => x.Address)
                    .HasMaxLength(255);

                builder.HasIndex(x => new { x.TenantId, x.Name });
                builder.HasIndex(x => new { x.TenantId, x.Code });
            }
        }

        public class InventoryStockEntityConfiguration : IEntityTypeConfiguration<InventoryStock>
        {
            public void Configure(EntityTypeBuilder<InventoryStock> builder)
            {
                builder.ToTable("InventoryStocks");

                builder.HasKey(x => x.Id);

                // ✅ One row per (Tenant, Item, Location)
                builder.HasIndex(x => new { x.TenantId, x.InventoryItemId, x.InventoryLocationId })
                    .IsUnique();

                builder.HasOne(x => x.InventoryItem)
                    .WithMany(i => i.Stocks)
                    .HasForeignKey(x => x.InventoryItemId)
                    .OnDelete(DeleteBehavior.Restrict);

                builder.HasOne(x => x.InventoryLocation)
                    .WithMany(l => l.Stocks)
                    .HasForeignKey(x => x.InventoryLocationId)
                    .OnDelete(DeleteBehavior.Restrict);

                builder.HasIndex(x => x.InventoryItemId);
                builder.HasIndex(x => x.InventoryLocationId);
            }
        }

        public class InventoryMovementEntityConfiguration : IEntityTypeConfiguration<InventoryMovement>
        {
            public void Configure(EntityTypeBuilder<InventoryMovement> builder)
            {
                builder.ToTable("InventoryMovements");

                builder.HasKey(x => x.Id);

                builder.Property(x => x.Reference)
                    .HasMaxLength(100);

                builder.Property(x => x.Note)
                    .HasMaxLength(500);

                builder.HasIndex(x => new { x.TenantId, x.CreatedAt });
                builder.HasIndex(x => new { x.TenantId, x.InventoryItemId, x.CreatedAt });

                builder.HasOne(x => x.InventoryItem)
                    .WithMany(i => i.Movements)
                    .HasForeignKey(x => x.InventoryItemId)
                    .OnDelete(DeleteBehavior.Restrict);

                builder.HasOne(x => x.FromLocation)
                    .WithMany(l => l.FromMovements)
                    .HasForeignKey(x => x.FromLocationId)
                    .OnDelete(DeleteBehavior.Restrict);

                builder.HasOne(x => x.ToLocation)
                    .WithMany(l => l.ToMovements)
                    .HasForeignKey(x => x.ToLocationId)
                    .OnDelete(DeleteBehavior.Restrict);
            }
        }

        // =========================================================
        // ✅ NEW: RequestPartUsage configuration
        // =========================================================

        public class RequestPartUsageEntityConfiguration : IEntityTypeConfiguration<RequestPartUsage>
        {
            public void Configure(EntityTypeBuilder<RequestPartUsage> builder)
            {
                builder.ToTable("RequestPartUsages");

                builder.HasKey(x => x.Id);

                builder.Property(x => x.Note)
                    .HasMaxLength(500);

                builder.HasIndex(x => x.MaintenanceRequestId);
                builder.HasIndex(x => new { x.TenantId, x.MaintenanceRequestId });

                builder.HasOne(x => x.MaintenanceRequest)
                    .WithMany()
                    .HasForeignKey(x => x.MaintenanceRequestId)
                    .OnDelete(DeleteBehavior.Cascade);

                builder.HasOne(x => x.InventoryItem)
                    .WithMany()
                    .HasForeignKey(x => x.InventoryItemId)
                    .OnDelete(DeleteBehavior.Restrict);

                builder.HasOne(x => x.InventoryLocation)
                    .WithMany()
                    .HasForeignKey(x => x.InventoryLocationId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Optional: if you have CreatedByUser navigation on RequestPartUsage, uncomment:
                // builder.HasOne<User>()
                //     .WithMany()
                //     .HasForeignKey(x => x.CreatedByUserId)
                //     .OnDelete(DeleteBehavior.Restrict);
            }
        }
    }
}
