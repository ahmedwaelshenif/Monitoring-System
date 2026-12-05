using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class changeimagedatatype : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FaceImage",
                table: "Visitors");

            migrationBuilder.DropColumn(
                name: "IdImage",
                table: "Visitors");

            migrationBuilder.DropColumn(
                name: "FaceImage",
                table: "Registration_Requests");

            migrationBuilder.DropColumn(
                name: "IdImage",
                table: "Registration_Requests");

            migrationBuilder.AddColumn<string>(
                name: "FaceImagePath",
                table: "Visitors",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "IdImagePath",
                table: "Visitors",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FaceImagePath",
                table: "Registration_Requests",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "IdImagePath",
                table: "Registration_Requests",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FaceImagePath",
                table: "Visitors");

            migrationBuilder.DropColumn(
                name: "IdImagePath",
                table: "Visitors");

            migrationBuilder.DropColumn(
                name: "FaceImagePath",
                table: "Registration_Requests");

            migrationBuilder.DropColumn(
                name: "IdImagePath",
                table: "Registration_Requests");

            migrationBuilder.AddColumn<byte[]>(
                name: "FaceImage",
                table: "Visitors",
                type: "varbinary(max)",
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<byte[]>(
                name: "IdImage",
                table: "Visitors",
                type: "varbinary(max)",
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<byte[]>(
                name: "FaceImage",
                table: "Registration_Requests",
                type: "varbinary(max)",
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<byte[]>(
                name: "IdImage",
                table: "Registration_Requests",
                type: "varbinary(max)",
                nullable: false,
                defaultValue: new byte[0]);
        }
    }
}
