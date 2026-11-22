using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace delibackend.Migrations
{
    /// <inheritdoc />
    public partial class addDriverDelvieryTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "OrderStatus",
                table: "delivery_table",
                type: "text",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<int>(
                name: "DriverId",
                table: "delivery_table",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "user_table",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserName = table.Column<string>(type: "text", nullable: false),
                    PhoneNumber = table.Column<string>(type: "text", nullable: false),
                    Email = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_table", x => x.UserId);
                });

            migrationBuilder.CreateTable(
                name: "driver_table",
                columns: table => new
                {
                    DriverId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    Latitude = table.Column<double>(type: "double precision", nullable: true),
                    Longitude = table.Column<double>(type: "double precision", nullable: true),
                    LocationUpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_driver_table", x => x.DriverId);
                    table.ForeignKey(
                        name: "FK_driver_table_user_table_UserId",
                        column: x => x.UserId,
                        principalTable: "user_table",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "driver_offer_table",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DriverId = table.Column<int>(type: "integer", nullable: false),
                    DeliveryId = table.Column<int>(type: "integer", nullable: false),
                    ExpireAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    OfferStatus = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_driver_offer_table", x => x.Id);
                    table.ForeignKey(
                        name: "FK_driver_offer_table_delivery_table_DeliveryId",
                        column: x => x.DeliveryId,
                        principalTable: "delivery_table",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_driver_offer_table_driver_table_DriverId",
                        column: x => x.DriverId,
                        principalTable: "driver_table",
                        principalColumn: "DriverId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_delivery_table_DriverId",
                table: "delivery_table",
                column: "DriverId");

            migrationBuilder.CreateIndex(
                name: "IX_driver_offer_table_DeliveryId",
                table: "driver_offer_table",
                column: "DeliveryId");

            migrationBuilder.CreateIndex(
                name: "IX_driver_offer_table_DriverId",
                table: "driver_offer_table",
                column: "DriverId");

            migrationBuilder.CreateIndex(
                name: "IX_driver_table_UserId",
                table: "driver_table",
                column: "UserId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_delivery_table_driver_table_DriverId",
                table: "delivery_table",
                column: "DriverId",
                principalTable: "driver_table",
                principalColumn: "DriverId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_delivery_table_driver_table_DriverId",
                table: "delivery_table");

            migrationBuilder.DropTable(
                name: "driver_offer_table");

            migrationBuilder.DropTable(
                name: "driver_table");

            migrationBuilder.DropTable(
                name: "user_table");

            migrationBuilder.DropIndex(
                name: "IX_delivery_table_DriverId",
                table: "delivery_table");

            migrationBuilder.DropColumn(
                name: "DriverId",
                table: "delivery_table");

            migrationBuilder.AlterColumn<int>(
                name: "OrderStatus",
                table: "delivery_table",
                type: "integer",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");
        }
    }
}
