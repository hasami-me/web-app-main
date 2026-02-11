using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MaintenanceWebApi.Models.Entities
{
    // Simple audit log / timeline entry for a MaintenanceRequest
    public class RequestActivity
    {
        public int Id { get; set; }

        public int MaintenanceRequestId { get; set; }
        public MaintenanceRequest? MaintenanceRequest { get; set; }

        // e.g. "StatusChanged", "Assigned", "Note"
        public string Type { get; set; } = RequestActivityType.Note;

        // Human readable message
        public string Message { get; set; } = "";

        public int? CreatedByUserId { get; set; }
        public User? CreatedByUser { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int TenantId { get; set; }
        public Tenant? Tenant { get; set; }

    }

    public static class RequestActivityType
    {
        public const string StatusChanged = "StatusChanged";
        public const string Assigned = "Assigned";
        public const string Note = "Note";
        public const string Feedback = "Feedback";
    }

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
}
