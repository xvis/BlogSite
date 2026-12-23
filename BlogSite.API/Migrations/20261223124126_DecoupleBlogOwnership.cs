using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BlogSite.API.Migrations
{
    /// <inheritdoc />
    public partial class DecoupleBlogOwnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Blogs_AspNetUsers_AuthorUserId",
                table: "Blogs");

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddForeignKey(
                name: "FK_Blogs_AspNetUsers_AuthorUserId",
                table: "Blogs",
                column: "AuthorUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
