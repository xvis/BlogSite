using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BlogSite.Blogs.Migrations
{
    /// <inheritdoc />
    public partial class AddSearchOutboxDelivery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PublishedAt",
                table: "BlogChangeEvents",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BlogChangeEvents_PublishedAt_Id",
                table: "BlogChangeEvents",
                columns: new[] { "PublishedAt", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BlogChangeEvents_PublishedAt_Id",
                table: "BlogChangeEvents");

            migrationBuilder.DropColumn(
                name: "PublishedAt",
                table: "BlogChangeEvents");
        }
    }
}
