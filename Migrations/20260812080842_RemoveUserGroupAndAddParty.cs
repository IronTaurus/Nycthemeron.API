using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nycthemeron.API.Migrations
{
    /// <inheritdoc />
    public partial class RemoveUserGroupAndAddParty : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Type",
                table: "RacialTraits",
                newName: "Types");

            migrationBuilder.AddColumn<string>(
                name: "Key",
                table: "Talent",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Key",
                table: "Races",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Modifier",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Type = table.Column<string>(type: "TEXT", nullable: false),
                    Value = table.Column<int>(type: "INTEGER", nullable: false),
                    Condition = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    RacialTraitId = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Modifier", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Modifier_RacialTraits_RacialTraitId",
                        column: x => x.RacialTraitId,
                        principalTable: "RacialTraits",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Party",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: true),
                    GameMasterUserId = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Party", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Party_User_GameMasterUserId",
                        column: x => x.GameMasterUserId,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "PartyMember",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PartyId = table.Column<int>(type: "INTEGER", nullable: false),
                    UserId = table.Column<int>(type: "INTEGER", nullable: false),
                    IsGameMaster = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PartyMember", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PartyMember_Party_PartyId",
                        column: x => x.PartyId,
                        principalTable: "Party",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PartyMember_User_UserId",
                        column: x => x.UserId,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Modifier_RacialTraitId",
                table: "Modifier",
                column: "RacialTraitId");

            migrationBuilder.CreateIndex(
                name: "IX_Party_GameMasterUserId",
                table: "Party",
                column: "GameMasterUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PartyMember_PartyId",
                table: "PartyMember",
                column: "PartyId");

            migrationBuilder.CreateIndex(
                name: "IX_PartyMember_UserId",
                table: "PartyMember",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Modifier");

            migrationBuilder.DropTable(
                name: "PartyMember");

            migrationBuilder.DropTable(
                name: "Party");

            migrationBuilder.DropColumn(
                name: "Key",
                table: "Talent");

            migrationBuilder.DropColumn(
                name: "Key",
                table: "Races");

            migrationBuilder.RenameColumn(
                name: "Types",
                table: "RacialTraits",
                newName: "Type");
        }
    }
}
