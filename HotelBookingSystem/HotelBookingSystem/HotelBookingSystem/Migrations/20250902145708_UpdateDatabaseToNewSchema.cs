using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelBookingSystem.Migrations
{
    /// <inheritdoc />
    public partial class UpdateDatabaseToNewSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ReceptionistId",
                table: "Payments",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Receptionists",
                columns: table => new
                {
                    ReceptionistId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FullName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Shift = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    Username = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Receptio__EC7B40E1C3F2B43A", x => x.ReceptionistId);
                    table.ForeignKey(
                        name: "FK__Receptio__Usern__5812160E",
                        column: x => x.Username,
                        principalTable: "Accounts",
                        principalColumn: "Username");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Payments_ReceptionistId",
                table: "Payments",
                column: "ReceptionistId");

            migrationBuilder.CreateIndex(
                name: "IX_Receptionists_Username",
                table: "Receptionists",
                column: "Username");

            migrationBuilder.AddForeignKey(
                name: "FK__Payments__Recept__4F7CD00D",
                table: "Payments",
                column: "ReceptionistId",
                principalTable: "Receptionists",
                principalColumn: "ReceptionistId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK__Payments__Recept__4F7CD00D",
                table: "Payments");

            migrationBuilder.DropTable(
                name: "Receptionists");

            migrationBuilder.DropIndex(
                name: "IX_Payments_ReceptionistId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "ReceptionistId",
                table: "Payments");
        }
    }
}
