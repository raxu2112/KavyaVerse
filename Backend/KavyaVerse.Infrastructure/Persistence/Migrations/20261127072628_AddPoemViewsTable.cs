using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KavyaVerse.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPoemViewsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PoemViews",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PoemId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: true),
                    ViewerHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    ViewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PoemViews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PoemViews_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PoemViews_Poems_PoemId",
                        column: x => x.PoemId,
                        principalTable: "Poems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PoemViews_PoemId_UserId",
                table: "PoemViews",
                columns: new[] { "PoemId", "UserId" },
                unique: true,
                filter: "[UserId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PoemViews_PoemId_ViewerHash",
                table: "PoemViews",
                columns: new[] { "PoemId", "ViewerHash" },
                unique: true,
                filter: "[ViewerHash] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PoemViews_UserId",
                table: "PoemViews",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PoemViews");
        }
    }
}
