using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace VetApp.Migrations
{
    /// <inheritdoc />
    public partial class AddSpeciesAndServiceSpecies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Species",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Species", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Species_Name",
                table: "Species",
                column: "Name",
                unique: true);

            // Mevcut evcil hayvan kayıtlarının FK kısıtına takılmaması için sabit tür kataloğu önce eklenir.
            migrationBuilder.Sql("""
                INSERT INTO "Species" ("Name")
                VALUES ('Kedi'), ('Köpek'), ('Papağan'), ('Kuş'), ('Tavşan'), ('Kemirgen'), ('Sürüngen'), ('Diğer')
                ON CONFLICT ("Name") DO NOTHING;
                """);

            migrationBuilder.AddColumn<int>(
                name: "SpeciesId",
                table: "Pets",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "Pets" p
                SET "SpeciesId" = COALESCE(
                    (SELECT s."Id" FROM "Species" s WHERE LOWER(s."Name") = LOWER(TRIM(p."Species")) LIMIT 1),
                    (SELECT s."Id" FROM "Species" s WHERE s."Name" = 'Diğer' LIMIT 1)
                )
                WHERE p."SpeciesId" IS NULL;
                """);

            migrationBuilder.AlterColumn<int>(
                name: "SpeciesId",
                table: "Pets",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "Species",
                table: "Pets");

            migrationBuilder.CreateTable(
                name: "ServiceSpecies",
                columns: table => new
                {
                    ServicesId = table.Column<int>(type: "integer", nullable: false),
                    TargetSpeciesId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceSpecies", x => new { x.ServicesId, x.TargetSpeciesId });
                    table.ForeignKey(
                        name: "FK_ServiceSpecies_ClinicServices_ServicesId",
                        column: x => x.ServicesId,
                        principalTable: "ClinicServices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ServiceSpecies_Species_TargetSpeciesId",
                        column: x => x.TargetSpeciesId,
                        principalTable: "Species",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Pets_SpeciesId",
                table: "Pets",
                column: "SpeciesId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceSpecies_TargetSpeciesId",
                table: "ServiceSpecies",
                column: "TargetSpeciesId");

            migrationBuilder.AddForeignKey(
                name: "FK_Pets_Species_SpeciesId",
                table: "Pets",
                column: "SpeciesId",
                principalTable: "Species",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Species",
                table: "Pets",
                type: "character varying(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("""
                UPDATE "Pets" p
                SET "Species" = s."Name"
                FROM "Species" s
                WHERE p."SpeciesId" = s."Id";
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_Pets_Species_SpeciesId",
                table: "Pets");

            migrationBuilder.DropTable(
                name: "ServiceSpecies");

            migrationBuilder.DropTable(
                name: "Species");

            migrationBuilder.DropIndex(
                name: "IX_Pets_SpeciesId",
                table: "Pets");

            migrationBuilder.DropColumn(
                name: "SpeciesId",
                table: "Pets");
        }
    }
}
