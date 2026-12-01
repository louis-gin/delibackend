using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace delibackend.Migrations
{
    public partial class AddDeliverySearchDeadline : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "SearchDeadlineAt",
                table: "delivery_table",
                type: "timestamp with time zone",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SearchDeadlineAt",
                table: "delivery_table");
        }
    }
}