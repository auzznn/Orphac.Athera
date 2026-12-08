using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M62_SessionPlane : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "plane",
                schema: "identity",
                table: "user_sessions",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "CUSTOMER");

            migrationBuilder.Sql("""
                ALTER TABLE identity.user_sessions ADD CONSTRAINT ck_user_sessions_plane CHECK (plane IN ('CUSTOMER', 'OPERATOR'));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE identity.user_sessions DROP CONSTRAINT ck_user_sessions_plane;
                """);

            migrationBuilder.DropColumn(
                name: "plane",
                schema: "identity",
                table: "user_sessions");
        }
    }
}
