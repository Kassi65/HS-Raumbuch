using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HubeSoft.Raumbuch.Daten.Migrationen
{
    /// <inheritdoc />
    public partial class Wartung : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "AusstattungId",
                table: "Wartung",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "INTEGER");

            migrationBuilder.AddColumn<int>(
                name: "BrandmelderId",
                table: "Wartung",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "HeizkoerperId",
                table: "Wartung",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TuerId",
                table: "Wartung",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "InBetriebAb",
                table: "Tueren",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "WartungsintervallTage",
                table: "Tueren",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "InBetriebAb",
                table: "Heizkoerper",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "WartungsintervallTage",
                table: "Heizkoerper",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "InBetriebAb",
                table: "Brandmelder",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "WartungsintervallTage",
                table: "Brandmelder",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Wartung_BrandmelderId",
                table: "Wartung",
                column: "BrandmelderId");

            migrationBuilder.CreateIndex(
                name: "IX_Wartung_HeizkoerperId",
                table: "Wartung",
                column: "HeizkoerperId");

            migrationBuilder.CreateIndex(
                name: "IX_Wartung_TuerId",
                table: "Wartung",
                column: "TuerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Wartung_Brandmelder_BrandmelderId",
                table: "Wartung",
                column: "BrandmelderId",
                principalTable: "Brandmelder",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Wartung_Heizkoerper_HeizkoerperId",
                table: "Wartung",
                column: "HeizkoerperId",
                principalTable: "Heizkoerper",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Wartung_Tueren_TuerId",
                table: "Wartung",
                column: "TuerId",
                principalTable: "Tueren",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Wartung_Brandmelder_BrandmelderId",
                table: "Wartung");

            migrationBuilder.DropForeignKey(
                name: "FK_Wartung_Heizkoerper_HeizkoerperId",
                table: "Wartung");

            migrationBuilder.DropForeignKey(
                name: "FK_Wartung_Tueren_TuerId",
                table: "Wartung");

            migrationBuilder.DropIndex(
                name: "IX_Wartung_BrandmelderId",
                table: "Wartung");

            migrationBuilder.DropIndex(
                name: "IX_Wartung_HeizkoerperId",
                table: "Wartung");

            migrationBuilder.DropIndex(
                name: "IX_Wartung_TuerId",
                table: "Wartung");

            migrationBuilder.DropColumn(
                name: "BrandmelderId",
                table: "Wartung");

            migrationBuilder.DropColumn(
                name: "HeizkoerperId",
                table: "Wartung");

            migrationBuilder.DropColumn(
                name: "TuerId",
                table: "Wartung");

            migrationBuilder.DropColumn(
                name: "InBetriebAb",
                table: "Tueren");

            migrationBuilder.DropColumn(
                name: "WartungsintervallTage",
                table: "Tueren");

            migrationBuilder.DropColumn(
                name: "InBetriebAb",
                table: "Heizkoerper");

            migrationBuilder.DropColumn(
                name: "WartungsintervallTage",
                table: "Heizkoerper");

            migrationBuilder.DropColumn(
                name: "InBetriebAb",
                table: "Brandmelder");

            migrationBuilder.DropColumn(
                name: "WartungsintervallTage",
                table: "Brandmelder");

            migrationBuilder.AlterColumn<int>(
                name: "AusstattungId",
                table: "Wartung",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "INTEGER",
                oldNullable: true);
        }
    }
}
