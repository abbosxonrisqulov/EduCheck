using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduCheck.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AuditLogIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_activity_logs_action_created_at_utc",
                table: "activity_logs",
                columns: new[] { "action", "created_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_activity_logs_created_at_utc",
                table: "activity_logs",
                column: "created_at_utc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_activity_logs_action_created_at_utc",
                table: "activity_logs");

            migrationBuilder.DropIndex(
                name: "ix_activity_logs_created_at_utc",
                table: "activity_logs");
        }
    }
}
