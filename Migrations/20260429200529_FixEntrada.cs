using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Projeto.LMMM.Api.Migrations
{
    /// <inheritdoc />
    public partial class FixEntrada : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Motivo",
                table: "Entradas",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Motivo",
                table: "Entradas");
        }
    }
}
