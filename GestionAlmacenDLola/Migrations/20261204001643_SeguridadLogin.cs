using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionAlmacenDLola.Migrations
{
    /// <inheritdoc />
    public partial class SeguridadLogin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "BloqueadoHasta",
                table: "Usuarios",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IntentosFallidos",
                table: "Usuarios",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "TokenRecuperacionExpira",
                table: "Usuarios",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TokenRecuperacionHash",
                table: "Usuarios",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UltimaIpIntento",
                table: "Usuarios",
                type: "nvarchar(45)",
                maxLength: 45,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Usuarios",
                keyColumn: "IdUsuario",
                keyValue: 1,
                columns: new[] { "BloqueadoHasta", "IntentosFallidos", "TokenRecuperacionExpira", "TokenRecuperacionHash", "UltimaIpIntento" },
                values: new object[] { null, 0, null, null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BloqueadoHasta",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "IntentosFallidos",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "TokenRecuperacionExpira",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "TokenRecuperacionHash",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "UltimaIpIntento",
                table: "Usuarios");
        }
    }
}
