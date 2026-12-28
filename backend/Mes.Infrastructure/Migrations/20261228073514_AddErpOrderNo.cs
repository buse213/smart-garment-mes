using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mes.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddErpOrderNo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ErpOrderNo",
                table: "WorkOrders",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReportedToErpAt",
                table: "WorkOrders",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_ErpOrderNo",
                table: "WorkOrders",
                column: "ErpOrderNo",
                unique: true,
                filter: "[ErpOrderNo] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WorkOrders_ErpOrderNo",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "ErpOrderNo",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "ReportedToErpAt",
                table: "WorkOrders");
        }
    }
}
