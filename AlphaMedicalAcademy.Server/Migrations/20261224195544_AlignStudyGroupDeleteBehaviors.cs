using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class AlignStudyGroupDeleteBehaviors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StudyGroupEventAttendees_AspNetUsers_UserId",
                table: "StudyGroupEventAttendees");

            migrationBuilder.DropForeignKey(
                name: "FK_StudyGroupEventAttendees_StudyGroupEvents_StudyGroupEventId",
                table: "StudyGroupEventAttendees");

            migrationBuilder.DropForeignKey(
                name: "FK_StudyGroupEvents_AspNetUsers_CreatorUserId",
                table: "StudyGroupEvents");

            migrationBuilder.DropForeignKey(
                name: "FK_StudyGroupEvents_StudyGroups_StudyGroupId",
                table: "StudyGroupEvents");

            migrationBuilder.DropForeignKey(
                name: "FK_StudyGroupMembers_AspNetUsers_UserId",
                table: "StudyGroupMembers");

            migrationBuilder.DropForeignKey(
                name: "FK_StudyGroupMembers_StudyGroups_StudyGroupId",
                table: "StudyGroupMembers");

            migrationBuilder.DropForeignKey(
                name: "FK_StudyGroupPosts_AspNetUsers_AuthorUserId",
                table: "StudyGroupPosts");

            migrationBuilder.DropForeignKey(
                name: "FK_StudyGroupPosts_StudyGroups_StudyGroupId",
                table: "StudyGroupPosts");

            migrationBuilder.AddForeignKey(
                name: "FK_StudyGroupEventAttendees_AspNetUsers_UserId",
                table: "StudyGroupEventAttendees",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_StudyGroupEventAttendees_StudyGroupEvents_StudyGroupEventId",
                table: "StudyGroupEventAttendees",
                column: "StudyGroupEventId",
                principalTable: "StudyGroupEvents",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_StudyGroupEvents_AspNetUsers_CreatorUserId",
                table: "StudyGroupEvents",
                column: "CreatorUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_StudyGroupEvents_StudyGroups_StudyGroupId",
                table: "StudyGroupEvents",
                column: "StudyGroupId",
                principalTable: "StudyGroups",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_StudyGroupMembers_AspNetUsers_UserId",
                table: "StudyGroupMembers",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_StudyGroupMembers_StudyGroups_StudyGroupId",
                table: "StudyGroupMembers",
                column: "StudyGroupId",
                principalTable: "StudyGroups",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_StudyGroupPosts_AspNetUsers_AuthorUserId",
                table: "StudyGroupPosts",
                column: "AuthorUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_StudyGroupPosts_StudyGroups_StudyGroupId",
                table: "StudyGroupPosts",
                column: "StudyGroupId",
                principalTable: "StudyGroups",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StudyGroupEventAttendees_AspNetUsers_UserId",
                table: "StudyGroupEventAttendees");

            migrationBuilder.DropForeignKey(
                name: "FK_StudyGroupEventAttendees_StudyGroupEvents_StudyGroupEventId",
                table: "StudyGroupEventAttendees");

            migrationBuilder.DropForeignKey(
                name: "FK_StudyGroupEvents_AspNetUsers_CreatorUserId",
                table: "StudyGroupEvents");

            migrationBuilder.DropForeignKey(
                name: "FK_StudyGroupEvents_StudyGroups_StudyGroupId",
                table: "StudyGroupEvents");

            migrationBuilder.DropForeignKey(
                name: "FK_StudyGroupMembers_AspNetUsers_UserId",
                table: "StudyGroupMembers");

            migrationBuilder.DropForeignKey(
                name: "FK_StudyGroupMembers_StudyGroups_StudyGroupId",
                table: "StudyGroupMembers");

            migrationBuilder.DropForeignKey(
                name: "FK_StudyGroupPosts_AspNetUsers_AuthorUserId",
                table: "StudyGroupPosts");

            migrationBuilder.DropForeignKey(
                name: "FK_StudyGroupPosts_StudyGroups_StudyGroupId",
                table: "StudyGroupPosts");

            migrationBuilder.AddForeignKey(
                name: "FK_StudyGroupEventAttendees_AspNetUsers_UserId",
                table: "StudyGroupEventAttendees",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_StudyGroupEventAttendees_StudyGroupEvents_StudyGroupEventId",
                table: "StudyGroupEventAttendees",
                column: "StudyGroupEventId",
                principalTable: "StudyGroupEvents",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_StudyGroupEvents_AspNetUsers_CreatorUserId",
                table: "StudyGroupEvents",
                column: "CreatorUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_StudyGroupEvents_StudyGroups_StudyGroupId",
                table: "StudyGroupEvents",
                column: "StudyGroupId",
                principalTable: "StudyGroups",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_StudyGroupMembers_AspNetUsers_UserId",
                table: "StudyGroupMembers",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_StudyGroupMembers_StudyGroups_StudyGroupId",
                table: "StudyGroupMembers",
                column: "StudyGroupId",
                principalTable: "StudyGroups",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_StudyGroupPosts_AspNetUsers_AuthorUserId",
                table: "StudyGroupPosts",
                column: "AuthorUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_StudyGroupPosts_StudyGroups_StudyGroupId",
                table: "StudyGroupPosts",
                column: "StudyGroupId",
                principalTable: "StudyGroups",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
