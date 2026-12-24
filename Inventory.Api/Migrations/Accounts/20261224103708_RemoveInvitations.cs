using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Api.Migrations.Accounts
{
    /// <inheritdoc />
    public partial class RemoveInvitations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_InvitationDigest",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "InvitationDigest",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "InvitationExpiry",
                table: "AspNetUsers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "InvitationDigest",
                table: "AspNetUsers",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "InvitationExpiry",
                table: "AspNetUsers",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_InvitationDigest",
                table: "AspNetUsers",
                column: "InvitationDigest",
                unique: true,
                filter: "[InvitationDigest] IS NOT NULL");
        }
    }
}
