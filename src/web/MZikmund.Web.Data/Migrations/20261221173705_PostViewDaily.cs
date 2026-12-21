using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MZikmund.Web.Data.Migrations;

/// <inheritdoc />
public partial class _20261221173705_PostViewDaily : Migration
{
	/// <inheritdoc />
	protected override void Up(MigrationBuilder migrationBuilder)
	{
		migrationBuilder.CreateTable(
			name: "PostViewDaily",
			columns: table => new
			{
				PostId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
				Date = table.Column<DateOnly>(type: "date", nullable: false),
				Source = table.Column<int>(type: "int", nullable: false),
				Views = table.Column<int>(type: "int", nullable: false),
				Visitors = table.Column<int>(type: "int", nullable: false)
			},
			constraints: table =>
			{
				table.PrimaryKey("PK_PostViewDaily", x => new { x.PostId, x.Date, x.Source });
				table.ForeignKey(
					name: "FK_PostViewDaily_Post_PostId",
					column: x => x.PostId,
					principalTable: "Post",
					principalColumn: "Id",
					onDelete: ReferentialAction.Cascade);
			});

		migrationBuilder.CreateIndex(
			name: "IX_PostViewDaily_Date",
			table: "PostViewDaily",
			column: "Date");
	}

	/// <inheritdoc />
	protected override void Down(MigrationBuilder migrationBuilder)
	{
		migrationBuilder.DropTable(
			name: "PostViewDaily");
	}
}
