using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace delibackend.Migrations
{
    /// <inheritdoc />
    public partial class seedinitdataforuseranddrivertable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "user_table",
                columns: new[] { "UserId", "Email", "PhoneNumber", "UserName" },
                values: new object[] { 1, "mymail@gamil.com", "123123", "Aung Aung" });

            migrationBuilder.InsertData(
                table: "driver_table",
                columns: new[] { "DriverId", "IsAvailable", "Latitude", "LocationUpdatedAt", "Longitude", "UserId" },
                values: new object[] { 1, true, null, null, null, 1 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "driver_table",
                keyColumn: "DriverId",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "user_table",
                keyColumn: "UserId",
                keyValue: 1);
        }
    }
}
