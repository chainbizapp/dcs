using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DCS.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFileRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "role",
                table: "file_references",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "Source");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "role",
                table: "file_references");
        }
    }
}
