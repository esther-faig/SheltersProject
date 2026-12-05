using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddShelterFloorAndFeatureVotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Floor",
                table: "Shelter",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ShelterFeatureVote",
                columns: table => new
                {
                    ShelterFeatureVoteId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ShelterId = table.Column<int>(type: "int", nullable: false),
                    PreferenceId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    IsAvailable = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShelterFeatureVote", x => x.ShelterFeatureVoteId);
                    table.ForeignKey(
                        name: "FK_ShelterFeatureVote_Preference_PreferenceId",
                        column: x => x.PreferenceId,
                        principalTable: "Preference",
                        principalColumn: "PreferenceId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ShelterFeatureVote_Shelter_ShelterId",
                        column: x => x.ShelterId,
                        principalTable: "Shelter",
                        principalColumn: "ShelterId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ShelterFeatureVote_User_UserId",
                        column: x => x.UserId,
                        principalTable: "User",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ShelterFeatureVote_PreferenceId",
                table: "ShelterFeatureVote",
                column: "PreferenceId");

            migrationBuilder.CreateIndex(
                name: "IX_ShelterFeatureVote_ShelterId_PreferenceId_UserId",
                table: "ShelterFeatureVote",
                columns: new[] { "ShelterId", "PreferenceId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShelterFeatureVote_UserId",
                table: "ShelterFeatureVote",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ShelterFeatureVote");

            migrationBuilder.DropColumn(
                name: "Floor",
                table: "Shelter");
        }
    }
}
