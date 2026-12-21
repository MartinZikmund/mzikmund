using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MZikmund.Web.Data.Migrations;

/// <inheritdoc />
public partial class _20261221172954_BlobMetadataDimensions : Migration
{
	/// <inheritdoc />
	protected override void Up(MigrationBuilder migrationBuilder)
	{
		migrationBuilder.AddColumn<int>(
			name: "Height",
			table: "BlobMetadata",
			type: "int",
			nullable: true);

		migrationBuilder.AddColumn<int>(
			name: "Width",
			table: "BlobMetadata",
			type: "int",
			nullable: true);
	}

	/// <inheritdoc />
	protected override void Down(MigrationBuilder migrationBuilder)
	{
		migrationBuilder.DropColumn(
			name: "Height",
			table: "BlobMetadata");

		migrationBuilder.DropColumn(
			name: "Width",
			table: "BlobMetadata");
	}
}
