using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SkillBridge.Migrations
{
    /// <inheritdoc />
    public partial class FixUserSkillRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserSkills_Users_UserId1",
                table: "UserSkills");

            migrationBuilder.DropIndex(
                name: "IX_UserSkills_UserId1",
                table: "UserSkills");

            migrationBuilder.DropColumn(
                name: "UserId1",
                table: "UserSkills");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "UserId1",
                table: "UserSkills",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserSkills_UserId1",
                table: "UserSkills",
                column: "UserId1");

            migrationBuilder.AddForeignKey(
                name: "FK_UserSkills_Users_UserId1",
                table: "UserSkills",
                column: "UserId1",
                principalTable: "Users",
                principalColumn: "UserId");
        }
    }
}
