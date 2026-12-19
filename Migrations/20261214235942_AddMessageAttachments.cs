using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SkillBridge.Migrations
{
    /// <inheritdoc />
    public partial class AddMessageAttachments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TeamMembers_Teams_TeamId",
                table: "TeamMembers");

            migrationBuilder.AddColumn<int>(
                name: "SkillId1",
                table: "UserSkills",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "UserId1",
                table: "UserSkills",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeamId1",
                table: "TeamMembers",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProjectId1",
                table: "ProjectSkills",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SkillId1",
                table: "ProjectSkills",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentContentType",
                table: "Messages",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentKind",
                table: "Messages",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentOriginalName",
                table: "Messages",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentPath",
                table: "Messages",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "AttachmentSize",
                table: "Messages",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MeetingId1",
                table: "MeetingParticipants",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserSkills_SkillId1",
                table: "UserSkills",
                column: "SkillId1");

            migrationBuilder.CreateIndex(
                name: "IX_UserSkills_UserId1",
                table: "UserSkills",
                column: "UserId1");

            migrationBuilder.CreateIndex(
                name: "IX_TeamMembers_TeamId1",
                table: "TeamMembers",
                column: "TeamId1");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectSkills_ProjectId1",
                table: "ProjectSkills",
                column: "ProjectId1");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectSkills_SkillId1",
                table: "ProjectSkills",
                column: "SkillId1");

            migrationBuilder.CreateIndex(
                name: "IX_MeetingParticipants_MeetingId1",
                table: "MeetingParticipants",
                column: "MeetingId1");

            migrationBuilder.AddForeignKey(
                name: "FK_MeetingParticipants_Meetings_MeetingId1",
                table: "MeetingParticipants",
                column: "MeetingId1",
                principalTable: "Meetings",
                principalColumn: "MeetingId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectSkills_Projects_ProjectId1",
                table: "ProjectSkills",
                column: "ProjectId1",
                principalTable: "Projects",
                principalColumn: "ProjectId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectSkills_Skills_SkillId1",
                table: "ProjectSkills",
                column: "SkillId1",
                principalTable: "Skills",
                principalColumn: "SkillId");

            migrationBuilder.AddForeignKey(
                name: "FK_TeamMembers_Teams_TeamId",
                table: "TeamMembers",
                column: "TeamId",
                principalTable: "Teams",
                principalColumn: "TeamId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TeamMembers_Teams_TeamId1",
                table: "TeamMembers",
                column: "TeamId1",
                principalTable: "Teams",
                principalColumn: "TeamId");

            migrationBuilder.AddForeignKey(
                name: "FK_UserSkills_Skills_SkillId1",
                table: "UserSkills",
                column: "SkillId1",
                principalTable: "Skills",
                principalColumn: "SkillId");

            migrationBuilder.AddForeignKey(
                name: "FK_UserSkills_Users_UserId1",
                table: "UserSkills",
                column: "UserId1",
                principalTable: "Users",
                principalColumn: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MeetingParticipants_Meetings_MeetingId1",
                table: "MeetingParticipants");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectSkills_Projects_ProjectId1",
                table: "ProjectSkills");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectSkills_Skills_SkillId1",
                table: "ProjectSkills");

            migrationBuilder.DropForeignKey(
                name: "FK_TeamMembers_Teams_TeamId",
                table: "TeamMembers");

            migrationBuilder.DropForeignKey(
                name: "FK_TeamMembers_Teams_TeamId1",
                table: "TeamMembers");

            migrationBuilder.DropForeignKey(
                name: "FK_UserSkills_Skills_SkillId1",
                table: "UserSkills");

            migrationBuilder.DropForeignKey(
                name: "FK_UserSkills_Users_UserId1",
                table: "UserSkills");

            migrationBuilder.DropIndex(
                name: "IX_UserSkills_SkillId1",
                table: "UserSkills");

            migrationBuilder.DropIndex(
                name: "IX_UserSkills_UserId1",
                table: "UserSkills");

            migrationBuilder.DropIndex(
                name: "IX_TeamMembers_TeamId1",
                table: "TeamMembers");

            migrationBuilder.DropIndex(
                name: "IX_ProjectSkills_ProjectId1",
                table: "ProjectSkills");

            migrationBuilder.DropIndex(
                name: "IX_ProjectSkills_SkillId1",
                table: "ProjectSkills");

            migrationBuilder.DropIndex(
                name: "IX_MeetingParticipants_MeetingId1",
                table: "MeetingParticipants");

            migrationBuilder.DropColumn(
                name: "SkillId1",
                table: "UserSkills");

            migrationBuilder.DropColumn(
                name: "UserId1",
                table: "UserSkills");

            migrationBuilder.DropColumn(
                name: "TeamId1",
                table: "TeamMembers");

            migrationBuilder.DropColumn(
                name: "ProjectId1",
                table: "ProjectSkills");

            migrationBuilder.DropColumn(
                name: "SkillId1",
                table: "ProjectSkills");

            migrationBuilder.DropColumn(
                name: "AttachmentContentType",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "AttachmentKind",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "AttachmentOriginalName",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "AttachmentPath",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "AttachmentSize",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "MeetingId1",
                table: "MeetingParticipants");

            migrationBuilder.AddForeignKey(
                name: "FK_TeamMembers_Teams_TeamId",
                table: "TeamMembers",
                column: "TeamId",
                principalTable: "Teams",
                principalColumn: "TeamId",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
