using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DCS.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPgTrgmIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Enable pg_trgm for trigram-based full-text search (ILIKE performance)
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS pg_trgm;");

            // GIN trigram index on documents.title — supports fast ILIKE '%...%' queries
            migrationBuilder.Sql(
                "CREATE INDEX IF NOT EXISTS idx_documents_title_trgm " +
                "ON documents USING gin (title gin_trgm_ops) " +
                "WHERE deleted_at IS NULL;");

            // GIN trigram index on documents.document_code
            migrationBuilder.Sql(
                "CREATE INDEX IF NOT EXISTS idx_documents_code_trgm " +
                "ON documents USING gin (document_code gin_trgm_ops) " +
                "WHERE deleted_at IS NULL;");

            // BTree covering index for common list queries (state + updated_at)
            migrationBuilder.Sql(
                "CREATE INDEX IF NOT EXISTS idx_documents_state_updated " +
                "ON documents (state, updated_at DESC) " +
                "WHERE deleted_at IS NULL;");

            // BTree index for review due date reminders
            migrationBuilder.Sql(
                "CREATE INDEX IF NOT EXISTS idx_documents_review_due " +
                "ON documents (review_due_date) " +
                "WHERE state = 'effective' AND deleted_at IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS idx_documents_review_due;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS idx_documents_state_updated;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS idx_documents_code_trgm;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS idx_documents_title_trgm;");
        }
    }
}
