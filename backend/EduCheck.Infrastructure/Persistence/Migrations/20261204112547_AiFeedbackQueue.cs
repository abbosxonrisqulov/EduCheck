using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduCheck.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AiFeedbackQueue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "explanation",
                table: "ai_feedback",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<DateTime>(
                name: "completed_at_utc",
                table: "ai_feedback",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "error_message",
                table: "ai_feedback",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "requested_by_id",
                table: "ai_feedback",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<int>(
                name: "retry_count",
                table: "ai_feedback",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "started_at_utc",
                table: "ai_feedback",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "ai_feedback",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Ready");

            migrationBuilder.CreateIndex(
                name: "ix_ai_feedback_requested_by_id_created_at_utc",
                table: "ai_feedback",
                columns: new[] { "requested_by_id", "created_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_ai_feedback_status",
                table: "ai_feedback",
                column: "status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_ai_feedback_requested_by_id_created_at_utc",
                table: "ai_feedback");

            migrationBuilder.DropIndex(
                name: "ix_ai_feedback_status",
                table: "ai_feedback");

            migrationBuilder.DropColumn(
                name: "completed_at_utc",
                table: "ai_feedback");

            migrationBuilder.DropColumn(
                name: "error_message",
                table: "ai_feedback");

            migrationBuilder.DropColumn(
                name: "requested_by_id",
                table: "ai_feedback");

            migrationBuilder.DropColumn(
                name: "retry_count",
                table: "ai_feedback");

            migrationBuilder.DropColumn(
                name: "started_at_utc",
                table: "ai_feedback");

            migrationBuilder.DropColumn(
                name: "status",
                table: "ai_feedback");

            migrationBuilder.AlterColumn<string>(
                name: "explanation",
                table: "ai_feedback",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);
        }
    }
}
