using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookNest.API.Migrations
{
    /// <inheritdoc />
    public partial class AddRazorpayFinePayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Teachers_Counters",
                table: "Teachers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Students_Counters",
                table: "Students");

            migrationBuilder.AddColumn<decimal>(
                name: "PaidFine",
                table: "Teachers",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PaidFine",
                table: "Students",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "FinePayments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RazorpayOrderId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    RazorpayPaymentId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Receipt = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PaidAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinePayments", x => x.Id);
                    table.CheckConstraint("CK_FinePayments_Amount", "Amount > 0");
                    table.ForeignKey(
                        name: "FK_FinePayments_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Teachers_Counters",
                table: "Teachers",
                sql: "ActiveBorrowings >= 0 AND TotalReturned >= 0 AND TotalBorrowed = ActiveBorrowings + TotalReturned AND OnTimeReturns BETWEEN 0 AND TotalReturned AND TotalFine >= 0 AND PaidFine >= 0 AND PaidFine <= TotalFine AND WalletBalance >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Students_Counters",
                table: "Students",
                sql: "ActiveBorrowings >= 0 AND TotalReturned >= 0 AND TotalBorrowed = ActiveBorrowings + TotalReturned AND OnTimeReturns BETWEEN 0 AND TotalReturned AND TotalFine >= 0 AND PaidFine >= 0 AND PaidFine <= TotalFine AND WalletBalance >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_FinePayments_RazorpayOrderId",
                table: "FinePayments",
                column: "RazorpayOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FinePayments_UserId",
                table: "FinePayments",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FinePayments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Teachers_Counters",
                table: "Teachers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Students_Counters",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "PaidFine",
                table: "Teachers");

            migrationBuilder.DropColumn(
                name: "PaidFine",
                table: "Students");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Teachers_Counters",
                table: "Teachers",
                sql: "ActiveBorrowings >= 0 AND TotalReturned >= 0 AND TotalBorrowed = ActiveBorrowings + TotalReturned AND OnTimeReturns BETWEEN 0 AND TotalReturned AND TotalFine >= 0 AND WalletBalance >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Students_Counters",
                table: "Students",
                sql: "ActiveBorrowings >= 0 AND TotalReturned >= 0 AND TotalBorrowed = ActiveBorrowings + TotalReturned AND OnTimeReturns BETWEEN 0 AND TotalReturned AND TotalFine >= 0 AND WalletBalance >= 0");
        }
    }
}
