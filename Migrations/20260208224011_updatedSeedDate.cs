using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MaintenanceWebApi.Migrations
{
    /// <inheritdoc />
    public partial class updatedSeedDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Tenants",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Slug = table.Column<string>(type: "text", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tenants", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    FullName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    PasswordHash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "User"),
                    PhoneNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Address = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    LastLoginAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FailedLoginAttempts = table.Column<int>(type: "integer", nullable: false),
                    LockoutEnd = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Users_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MaintenanceRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    Category = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    Priority = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Medium"),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    Location = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    ImageUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ScheduledDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AssignedToUserId = table.Column<int>(type: "integer", nullable: true),
                    FirstResponseAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    InProgressAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Rating = table.Column<int>(type: "integer", nullable: true),
                    Feedback = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenanceRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MaintenanceRequests_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MaintenanceRequests_Users_AssignedToUserId",
                        column: x => x.AssignedToUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_MaintenanceRequests_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaintenanceRequestId = table.Column<int>(type: "integer", nullable: true),
                    UserId = table.Column<int>(type: "integer", nullable: true),
                    Channel = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "Telegram"),
                    Subject = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Message = table.Column<string>(type: "TEXT", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    Recipient = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ErrorMessage = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    RetryCount = table.Column<int>(type: "integer", nullable: false),
                    SentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReadAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ExternalId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notifications_MaintenanceRequests_MaintenanceRequestId",
                        column: x => x.MaintenanceRequestId,
                        principalTable: "MaintenanceRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Notifications_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Notifications_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "RequestActivities",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaintenanceRequestId = table.Column<int>(type: "integer", nullable: false),
                    Type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Message = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedByUserId = table.Column<int>(type: "integer", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RequestActivities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RequestActivities_MaintenanceRequests_MaintenanceRequestId",
                        column: x => x.MaintenanceRequestId,
                        principalTable: "MaintenanceRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RequestActivities_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RequestActivities_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.InsertData(
                table: "Tenants",
                columns: new[] { "Id", "CreatedAt", "IsActive", "Name", "Slug" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), true, "Baze University", "baze-university" },
                    { 2, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), true, "Nile University", "nile-university" },
                    { 3, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), true, "University of Abuja", "university-of-abuja" }
                });

            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "Id", "Address", "CreatedAt", "Email", "FailedLoginAttempts", "FullName", "IsActive", "LastLoginAt", "LockoutEnd", "PasswordHash", "PhoneNumber", "Role", "TenantId", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, null, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), "superadmin@maintenance.com", 0, "System Super Admin", true, null, null, "$2a$11$.oaC..8kzIpw3utoGjahE.l0DQvsNbzHVKRQIO6OpRFseP5aXXO.W", null, "SuperAdmin", 1, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 2, null, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), "admin@baze.com", 0, "Baze Admin", true, null, null, "$2a$11$.oaC..8kzIpw3utoGjahE.l0DQvsNbzHVKRQIO6OpRFseP5aXXO.W", null, "Admin", 1, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 3, null, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), "staff1@baze.com", 0, "Baze Staff 1", true, null, null, "$2a$11$.oaC..8kzIpw3utoGjahE.l0DQvsNbzHVKRQIO6OpRFseP5aXXO.W", null, "Staff", 1, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 4, null, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), "staff2@baze.com", 0, "Baze Staff 2", true, null, null, "$2a$11$.oaC..8kzIpw3utoGjahE.l0DQvsNbzHVKRQIO6OpRFseP5aXXO.W", null, "Staff", 1, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 5, null, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), "user1@baze.com", 0, "Baze User 1", true, null, null, "$2a$11$.oaC..8kzIpw3utoGjahE.l0DQvsNbzHVKRQIO6OpRFseP5aXXO.W", null, "User", 1, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 6, null, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), "user2@baze.com", 0, "Baze User 2", true, null, null, "$2a$11$.oaC..8kzIpw3utoGjahE.l0DQvsNbzHVKRQIO6OpRFseP5aXXO.W", null, "User", 1, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 7, null, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), "admin@nile.com", 0, "Nile Admin", true, null, null, "$2a$11$.oaC..8kzIpw3utoGjahE.l0DQvsNbzHVKRQIO6OpRFseP5aXXO.W", null, "Admin", 2, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 8, null, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), "staff1@nile.com", 0, "Nile Staff 1", true, null, null, "$2a$11$.oaC..8kzIpw3utoGjahE.l0DQvsNbzHVKRQIO6OpRFseP5aXXO.W", null, "Staff", 2, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 9, null, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), "staff2@nile.com", 0, "Nile Staff 2", true, null, null, "$2a$11$.oaC..8kzIpw3utoGjahE.l0DQvsNbzHVKRQIO6OpRFseP5aXXO.W", null, "Staff", 2, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 10, null, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), "user1@nile.com", 0, "Nile User 1", true, null, null, "$2a$11$.oaC..8kzIpw3utoGjahE.l0DQvsNbzHVKRQIO6OpRFseP5aXXO.W", null, "User", 2, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 11, null, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), "user2@nile.com", 0, "Nile User 2", true, null, null, "$2a$11$.oaC..8kzIpw3utoGjahE.l0DQvsNbzHVKRQIO6OpRFseP5aXXO.W", null, "User", 2, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 12, null, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), "admin@uniabuja.com", 0, "UniAbuja Admin", true, null, null, "$2a$11$.oaC..8kzIpw3utoGjahE.l0DQvsNbzHVKRQIO6OpRFseP5aXXO.W", null, "Admin", 3, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 13, null, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), "staff1@uniabuja.com", 0, "UniAbuja Staff 1", true, null, null, "$2a$11$.oaC..8kzIpw3utoGjahE.l0DQvsNbzHVKRQIO6OpRFseP5aXXO.W", null, "Staff", 3, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 14, null, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), "staff2@uniabuja.com", 0, "UniAbuja Staff 2", true, null, null, "$2a$11$.oaC..8kzIpw3utoGjahE.l0DQvsNbzHVKRQIO6OpRFseP5aXXO.W", null, "Staff", 3, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 15, null, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), "user1@uniabuja.com", 0, "UniAbuja User 1", true, null, null, "$2a$11$.oaC..8kzIpw3utoGjahE.l0DQvsNbzHVKRQIO6OpRFseP5aXXO.W", null, "User", 3, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 16, null, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), "user2@uniabuja.com", 0, "UniAbuja User 2", true, null, null, "$2a$11$.oaC..8kzIpw3utoGjahE.l0DQvsNbzHVKRQIO6OpRFseP5aXXO.W", null, "User", 3, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.InsertData(
                table: "MaintenanceRequests",
                columns: new[] { "Id", "AssignedToUserId", "Category", "CompletedAt", "CreatedAt", "Description", "Feedback", "FirstResponseAt", "ImageUrl", "InProgressAt", "IsActive", "Location", "Notes", "Priority", "Rating", "ScheduledDate", "Status", "TenantId", "Title", "UpdatedAt", "UserId" },
                values: new object[,]
                {
                    { 1, null, "Electrical", null, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), "Lights flickering in the main lecture hall.", null, null, null, null, true, "Baze University - Lecture Hall A", null, "Medium", null, null, "Pending", 1, "Lighting Issue - Lecture Hall", new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), 2 },
                    { 2, null, "Plumbing", null, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), "Water leaking under the sink in the restroom.", null, null, null, null, true, "Nile University - Admin Block Restroom", null, "High", null, null, "Pending", 2, "Water Leak - Restroom", new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), 7 },
                    { 3, null, "HVAC", null, new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), "Air conditioner not cooling in staff office.", null, null, null, null, true, "University of Abuja - Staff Office 2", null, "Medium", null, null, "Pending", 3, "AC Not Cooling", new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Utc), 12 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceRequests_AssignedToUserId",
                table: "MaintenanceRequests",
                column: "AssignedToUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceRequests_Category",
                table: "MaintenanceRequests",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceRequests_CreatedAt",
                table: "MaintenanceRequests",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceRequests_Priority",
                table: "MaintenanceRequests",
                column: "Priority");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceRequests_Status",
                table: "MaintenanceRequests",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceRequests_TenantId",
                table: "MaintenanceRequests",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceRequests_UserId",
                table: "MaintenanceRequests",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_Channel",
                table: "Notifications",
                column: "Channel");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_MaintenanceRequestId",
                table: "Notifications",
                column: "MaintenanceRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_Status",
                table: "Notifications",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_TenantId",
                table: "Notifications",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId",
                table: "Notifications",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_RequestActivities_CreatedAt",
                table: "RequestActivities",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_RequestActivities_CreatedByUserId",
                table: "RequestActivities",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_RequestActivities_MaintenanceRequestId",
                table: "RequestActivities",
                column: "MaintenanceRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_RequestActivities_TenantId",
                table: "RequestActivities",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Tenants_Slug",
                table: "Tenants",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_TenantId",
                table: "Users",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Notifications");

            migrationBuilder.DropTable(
                name: "RequestActivities");

            migrationBuilder.DropTable(
                name: "MaintenanceRequests");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropTable(
                name: "Tenants");
        }
    }
}
