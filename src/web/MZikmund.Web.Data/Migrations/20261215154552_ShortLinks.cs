using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MZikmund.Web.Data.Migrations;

/// <inheritdoc />
public partial class _20261215154552_ShortLinks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ShortLink",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Slug = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                TargetUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                PostId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsPermanent = table.Column<bool>(type: "bit", nullable: false),
                ClickCount = table.Column<long>(type: "bigint", nullable: false),
                CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                LastClickedOn = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ShortLink", x => x.Id);
                table.ForeignKey(
                    name: "FK_ShortLink_Post_PostId",
                    column: x => x.PostId,
                    principalTable: "Post",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ShortLink_PostId",
            table: "ShortLink",
            column: "PostId",
            unique: true,
            filter: "[PostId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_ShortLink_Slug",
            table: "ShortLink",
            column: "Slug",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ShortLink");
    }
}
