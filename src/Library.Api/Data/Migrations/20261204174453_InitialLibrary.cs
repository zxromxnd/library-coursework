using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Library.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialLibrary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "authors",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    given_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    family_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    pen_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_authors", x => x.id);
                    table.CheckConstraint("ck_author_name", "COALESCE(length(trim(given_name)),0) + COALESCE(length(trim(family_name)),0) + COALESCE(length(trim(pen_name)),0) > 0");
                });

            migrationBuilder.CreateTable(
                name: "editions",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    language = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    publication_year = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_editions", x => x.id);
                    table.CheckConstraint("ck_edition_language", "length(trim(language)) BETWEEN 2 AND 10");
                    table.CheckConstraint("ck_edition_title", "length(trim(title)) > 0");
                    table.CheckConstraint("ck_edition_year", "publication_year BETWEEN 1450 AND 2100");
                });

            migrationBuilder.CreateTable(
                name: "readers",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    given_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    family_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    phone = table.Column<string>(type: "character varying(13)", maxLength: 13, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_readers", x => x.id);
                    table.CheckConstraint("ck_reader_name", "length(trim(given_name)) > 0 AND length(trim(family_name)) > 0");
                    table.CheckConstraint("ck_reader_phone", "phone ~ '^\\+380[0-9]{9}$'");
                });

            migrationBuilder.CreateTable(
                name: "authorships",
                columns: table => new
                {
                    author_id = table.Column<int>(type: "integer", nullable: false),
                    edition_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_authorships", x => new { x.author_id, x.edition_id });
                    table.ForeignKey(
                        name: "FK_authorships_authors_author_id",
                        column: x => x.author_id,
                        principalTable: "authors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_authorships_editions_edition_id",
                        column: x => x.edition_id,
                        principalTable: "editions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "copies",
                columns: table => new
                {
                    inventory_number = table.Column<int>(type: "integer", nullable: false),
                    edition_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_copies", x => x.inventory_number);
                    table.CheckConstraint("ck_copy_number", "inventory_number > 0");
                    table.ForeignKey(
                        name: "FK_copies_editions_edition_id",
                        column: x => x.edition_id,
                        principalTable: "editions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "loans",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    reader_id = table.Column<int>(type: "integer", nullable: false),
                    inventory_number = table.Column<int>(type: "integer", nullable: false),
                    issued_on = table.Column<DateOnly>(type: "date", nullable: false),
                    due_on = table.Column<DateOnly>(type: "date", nullable: false),
                    returned_on = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loans", x => x.id);
                    table.CheckConstraint("ck_loan_dates", "due_on >= issued_on AND (returned_on IS NULL OR returned_on >= issued_on)");
                    table.ForeignKey(
                        name: "FK_loans_copies_inventory_number",
                        column: x => x.inventory_number,
                        principalTable: "copies",
                        principalColumn: "inventory_number",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loans_readers_reader_id",
                        column: x => x.reader_id,
                        principalTable: "readers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_authorships_edition_id",
                table: "authorships",
                column: "edition_id");

            migrationBuilder.CreateIndex(
                name: "IX_copies_edition_id",
                table: "copies",
                column: "edition_id");

            migrationBuilder.CreateIndex(
                name: "IX_editions_title",
                table: "editions",
                column: "title");

            migrationBuilder.CreateIndex(
                name: "IX_loans_due_on",
                table: "loans",
                column: "due_on",
                filter: "returned_on IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_loans_inventory_number",
                table: "loans",
                column: "inventory_number",
                unique: true,
                filter: "returned_on IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_loans_reader_id_issued_on",
                table: "loans",
                columns: new[] { "reader_id", "issued_on" });

            migrationBuilder.CreateIndex(
                name: "IX_readers_family_name_given_name",
                table: "readers",
                columns: new[] { "family_name", "given_name" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "authorships");

            migrationBuilder.DropTable(
                name: "loans");

            migrationBuilder.DropTable(
                name: "authors");

            migrationBuilder.DropTable(
                name: "copies");

            migrationBuilder.DropTable(
                name: "readers");

            migrationBuilder.DropTable(
                name: "editions");
        }
    }
}
