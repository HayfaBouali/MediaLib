using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediaLib.Api.Migrations
{
    /// <inheritdoc />
    public partial class AjouterStatutUtilisateur : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EstActif",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EstActif",
                table: "AspNetUsers");
        }
    }
}
