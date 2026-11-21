using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace delibackend.Migrations
{
    /// <inheritdoc />
    public partial class addDeliveryInstructionColumn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "deliveryInstruction",
                table: "delivery_table",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "deliveryInstruction",
                table: "delivery_table");
        }
    }
}
