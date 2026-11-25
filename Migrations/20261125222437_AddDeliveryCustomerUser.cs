using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace delibackend.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliveryCustomerUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CustomerUserId",
                table: "delivery_table",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_delivery_table_CustomerUserId",
                table: "delivery_table",
                column: "CustomerUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_delivery_table_user_table_CustomerUserId",
                table: "delivery_table",
                column: "CustomerUserId",
                principalTable: "user_table",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_delivery_table_user_table_CustomerUserId",
                table: "delivery_table");

            migrationBuilder.DropIndex(
                name: "IX_delivery_table_CustomerUserId",
                table: "delivery_table");

            migrationBuilder.DropColumn(
                name: "CustomerUserId",
                table: "delivery_table");
        }
    }
}
