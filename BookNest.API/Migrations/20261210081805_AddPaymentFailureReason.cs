using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookNest.API.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentFailureReason : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FailureReason",
                table: "FinePayments",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FailureReason",
                table: "FinePayments");
        }
    }
}
