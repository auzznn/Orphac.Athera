using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M47_TaxEvidenceSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "evidence_document_type",
                schema: "tax",
                table: "tax_determinations",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tax_evidence_document_type_snapshot",
                schema: "billing",
                table: "customer_invoices",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "evidence_document_type",
                schema: "tax",
                table: "tax_determinations");

            migrationBuilder.DropColumn(
                name: "tax_evidence_document_type_snapshot",
                schema: "billing",
                table: "customer_invoices");
        }
    }
}
