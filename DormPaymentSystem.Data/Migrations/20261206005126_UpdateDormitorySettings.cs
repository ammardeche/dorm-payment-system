using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DormPaymentSystem.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateDormitorySettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 650 is the old single "monthly rate" = the DOUBLE room rate.
            // Rename keeps the old value, so we do not lose it.
            migrationBuilder.RenameColumn(
                name: "StudentMonthlyRate",
                table: "DormitorySettings",
                newName: "StudentDoubleRate");

            migrationBuilder.AddColumn<decimal>(
                name: "StudentSingleRate",
                table: "DormitorySettings",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "InvitationRatePerNight",
                table: "DormitorySettings",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "InvitationRatePerNight",
                table: "DormitorySettings");

            migrationBuilder.DropColumn(
                name: "StudentSingleRate",
                table: "DormitorySettings");

            migrationBuilder.RenameColumn(
                name: "StudentDoubleRate",
                table: "DormitorySettings",
                newName: "StudentMonthlyRate");
        }
    }
}