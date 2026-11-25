using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace delibackend.Migrations
{
    /// <inheritdoc />
    public partial class addmoreseeddataDriverUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "user_table",
                columns: new[] { "UserId", "Email", "PhoneNumber", "UserName" },
                values: new object[] { 2, "lkj@gamil.com", "123123", "Paing Aung" });

            migrationBuilder.InsertData(
                table: "driver_table",
                columns: new[] { "DriverId", "IsAvailable", "Latitude", "LocationUpdatedAt", "Longitude", "UserId" },
                values: new object[] { 2, true, null, null, null, 2 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "driver_table",
                keyColumn: "DriverId",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "user_table",
                keyColumn: "UserId",
                keyValue: 2);
        }
    }
}
