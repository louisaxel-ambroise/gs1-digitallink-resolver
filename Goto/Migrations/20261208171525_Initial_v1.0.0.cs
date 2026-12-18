using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Goto.Migrations;

/// <inheritdoc />
public partial class _20261208171525_Initial_v100 : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Anchor",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Prefix = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                CompanyPrefix = table.Column<string>(type: "TEXT", nullable: false),
                Description = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Anchor", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "ApiKey",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Secret = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                Name = table.Column<string>(type: "TEXT", nullable: false),
                CompanyPrefix = table.Column<string>(type: "TEXT", nullable: false),
                BeginValidityDate = table.Column<long>(type: "INTEGER", nullable: false),
                EndValidityDate = table.Column<long>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ApiKey", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Insight",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                RecordDate = table.Column<long>(type: "INTEGER", nullable: false),
                RequestDate = table.Column<long>(type: "INTEGER", nullable: false),
                DigitalLink = table.Column<string>(type: "TEXT", nullable: true),
                CompanyPrefix = table.Column<string>(type: "TEXT", nullable: true),
                Url = table.Column<string>(type: "TEXT", nullable: false),
                AcceptLanguage = table.Column<string>(type: "TEXT", nullable: true),
                Accept = table.Column<string>(type: "TEXT", nullable: true),
                LinkCount = table.Column<int>(type: "INTEGER", nullable: false),
                StatusCode = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Insight", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AnchorLink",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                AnchorId = table.Column<int>(type: "INTEGER", nullable: false),
                Title = table.Column<string>(type: "TEXT", maxLength: 4096, nullable: false),
                RedirectUrl = table.Column<string>(type: "TEXT", maxLength: 4096, nullable: false),
                LinkType = table.Column<string>(type: "TEXT", nullable: false),
                Language = table.Column<string>(type: "TEXT", nullable: false),
                MediaType = table.Column<string>(type: "TEXT", nullable: false),
                ActiveFrom = table.Column<long>(type: "INTEGER", nullable: false),
                ActiveUntil = table.Column<long>(type: "INTEGER", nullable: false),
                IsDefault = table.Column<bool>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AnchorLink", x => x.Id);
                table.ForeignKey(
                    name: "FK_AnchorLink_Anchor_AnchorId",
                    column: x => x.AnchorId,
                    principalTable: "Anchor",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Anchor_CompanyPrefix_Prefix",
            table: "Anchor",
            columns: new[] { "CompanyPrefix", "Prefix" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AnchorLink_AnchorId",
            table: "AnchorLink",
            column: "AnchorId");

        migrationBuilder.CreateIndex(
            name: "IX_ApiKey_Secret",
            table: "ApiKey",
            column: "Secret",
            unique: true,
            filter: "EndValidityDate >= 6462216142847998012");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AnchorLink");

        migrationBuilder.DropTable(
            name: "ApiKey");

        migrationBuilder.DropTable(
            name: "Insight");

        migrationBuilder.DropTable(
            name: "Anchor");
    }
}
