using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookNest.API.Migrations
{
    /// <inheritdoc />
    public partial class AddEmailStatusTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "EmailSentAt",
                table: "NotificationLogs",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailStatus",
                table: "NotificationLogs",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "EmailSentAt",
                table: "FinePayments",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailStatus",
                table: "FinePayments",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EmailSentAt",
                table: "NotificationLogs");

            migrationBuilder.DropColumn(
                name: "EmailStatus",
                table: "NotificationLogs");

            migrationBuilder.DropColumn(
                name: "EmailSentAt",
                table: "FinePayments");

            migrationBuilder.DropColumn(
                name: "EmailStatus",
                table: "FinePayments");
        }
    }
}
