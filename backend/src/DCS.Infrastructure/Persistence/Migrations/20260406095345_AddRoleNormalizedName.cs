using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DCS.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRoleNormalizedName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "normalized_name",
                table: "roles",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "normalized_name",
                table: "roles");
        }
    }
}
