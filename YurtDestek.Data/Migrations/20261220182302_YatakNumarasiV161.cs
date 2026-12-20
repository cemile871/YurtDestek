using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace YurtDestek.Data.Migrations
{
    /// <inheritdoc />
    public partial class YatakNumarasiV161 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "YatakNumarasi",
                table: "Ogrenciler",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ogrenciler_OdaId_YatakNumarasi",
                table: "Ogrenciler",
                columns: new[] { "OdaId", "YatakNumarasi" },
                unique: true,
                filter: "\"AktifMi\" = TRUE AND \"YatakNumarasi\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Ogrenci_YatakNumarasi",
                table: "Ogrenciler",
                sql: "\"YatakNumarasi\" IS NULL OR \"YatakNumarasi\" > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Ogrenciler_OdaId_YatakNumarasi",
                table: "Ogrenciler");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Ogrenci_YatakNumarasi",
                table: "Ogrenciler");

            migrationBuilder.DropColumn(
                name: "YatakNumarasi",
                table: "Ogrenciler");
        }
    }
}
