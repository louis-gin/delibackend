using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace delibackend.Migrations
{
    /// <inheritdoc />
    public partial class modifydeliverytable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "OnlineStatus",
                table: "driver_table",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.UpdateData(
                table: "driver_table",
                keyColumn: "DriverId",
                keyValue: 1,
                columns: new[] { "Latitude", "Longitude", "OnlineStatus" },
                values: new object[] { 16.889725295637138, 96.197430791010405, false });

            migrationBuilder.UpdateData(
                table: "driver_table",
                keyColumn: "DriverId",
                keyValue: 2,
                columns: new[] { "Latitude", "Longitude", "OnlineStatus" },
                values: new object[] { 16.889025295637136, 96.190130791010404, true });

            migrationBuilder.InsertData(
                table: "user_table",
                columns: new[] { "UserId", "Email", "PhoneNumber", "UserName" },
                values: new object[,]
                {
                    { 3, "kyawkyaw@gmail.com", "09451234503", "Kyaw Kyaw" },
                    { 4, "thiha@gmail.com", "09451234504", "Thiha Zaw" },
                    { 5, "minkhant@gmail.com", "09451234505", "Min Khant" },
                    { 6, "zawlin@gmail.com", "09451234506", "Zaw Lin" },
                    { 7, "htetlin@gmail.com", "09451234507", "Htet Lin" },
                    { 8, "yehtut@gmail.com", "09451234508", "Ye Htut" },
                    { 9, "myoko@gmail.com", "09451234509", "Myo Ko" },
                    { 10, "nainglin@gmail.com", "09451234510", "Naing Lin" },
                    { 11, "aungmyo@gmail.com", "09451234511", "Aung Myo" },
                    { 12, "kaungset@gmail.com", "09451234512", "Kaung Set" }
                });

            migrationBuilder.InsertData(
                table: "driver_table",
                columns: new[] { "DriverId", "IsAvailable", "Latitude", "LocationUpdatedAt", "Longitude", "OnlineStatus", "UserId" },
                values: new object[,]
                {
                    { 3, true, 16.89124, null, 96.195120000000003, true, 3 },
                    { 4, true, 16.88785, null, 96.199309999999997, true, 4 },
                    { 5, true, 16.893409999999999, null, 96.192480000000003, false, 5 },
                    { 6, true, 16.885619999999999, null, 96.194749999999999, false, 6 },
                    { 7, true, 16.890889999999999, null, 96.201639999999998, true, 7 },
                    { 8, true, 16.886410000000001, null, 96.188919999999996, true, 8 },
                    { 9, true, 16.895119999999999, null, 96.198229999999995, false, 9 },
                    { 10, true, 16.883939999999999, null, 96.196809999999999, false, 10 },
                    { 11, true, 16.892150000000001, null, 96.187539999999998, true, 11 },
                    { 12, true, 16.888110000000001, null, 96.203890000000001, true, 12 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "driver_table",
                keyColumn: "DriverId",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "driver_table",
                keyColumn: "DriverId",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "driver_table",
                keyColumn: "DriverId",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "driver_table",
                keyColumn: "DriverId",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "driver_table",
                keyColumn: "DriverId",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "driver_table",
                keyColumn: "DriverId",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "driver_table",
                keyColumn: "DriverId",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "driver_table",
                keyColumn: "DriverId",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "driver_table",
                keyColumn: "DriverId",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "driver_table",
                keyColumn: "DriverId",
                keyValue: 12);

            migrationBuilder.DeleteData(
                table: "user_table",
                keyColumn: "UserId",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "user_table",
                keyColumn: "UserId",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "user_table",
                keyColumn: "UserId",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "user_table",
                keyColumn: "UserId",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "user_table",
                keyColumn: "UserId",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "user_table",
                keyColumn: "UserId",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "user_table",
                keyColumn: "UserId",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "user_table",
                keyColumn: "UserId",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "user_table",
                keyColumn: "UserId",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "user_table",
                keyColumn: "UserId",
                keyValue: 12);

            migrationBuilder.DropColumn(
                name: "OnlineStatus",
                table: "driver_table");

            migrationBuilder.UpdateData(
                table: "driver_table",
                keyColumn: "DriverId",
                keyValue: 1,
                columns: new[] { "Latitude", "Longitude" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "driver_table",
                keyColumn: "DriverId",
                keyValue: 2,
                columns: new[] { "Latitude", "Longitude" },
                values: new object[] { null, null });
        }
    }
}
