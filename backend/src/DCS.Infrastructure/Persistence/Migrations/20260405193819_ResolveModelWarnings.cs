using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DCS.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ResolveModelWarnings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_documents_document_categories_category_id",
                table: "documents");

            migrationBuilder.DropForeignKey(
                name: "FK_documents_users_owner_id",
                table: "documents");

            migrationBuilder.DropForeignKey(
                name: "FK_DocumentSequences_departments_DepartmentId",
                table: "DocumentSequences");

            migrationBuilder.DropForeignKey(
                name: "FK_DocumentSequences_document_categories_CategoryId",
                table: "DocumentSequences");

            migrationBuilder.DropForeignKey(
                name: "FK_file_references_document_versions_version_id",
                table: "file_references");

            migrationBuilder.DropForeignKey(
                name: "FK_user_roles_users_user_id",
                table: "user_roles");

            migrationBuilder.DropForeignKey(
                name: "FK_workflow_steps_workflow_templates_template_id",
                table: "workflow_steps");

            migrationBuilder.AddForeignKey(
                name: "FK_documents_document_categories_category_id",
                table: "documents",
                column: "category_id",
                principalTable: "document_categories",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_documents_users_owner_id",
                table: "documents",
                column: "owner_id",
                principalTable: "users",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_DocumentSequences_departments_DepartmentId",
                table: "DocumentSequences",
                column: "DepartmentId",
                principalTable: "departments",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_DocumentSequences_document_categories_CategoryId",
                table: "DocumentSequences",
                column: "CategoryId",
                principalTable: "document_categories",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_file_references_document_versions_version_id",
                table: "file_references",
                column: "version_id",
                principalTable: "document_versions",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_user_roles_users_user_id",
                table: "user_roles",
                column: "user_id",
                principalTable: "users",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_workflow_steps_workflow_templates_template_id",
                table: "workflow_steps",
                column: "template_id",
                principalTable: "workflow_templates",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_documents_document_categories_category_id",
                table: "documents");

            migrationBuilder.DropForeignKey(
                name: "FK_documents_users_owner_id",
                table: "documents");

            migrationBuilder.DropForeignKey(
                name: "FK_DocumentSequences_departments_DepartmentId",
                table: "DocumentSequences");

            migrationBuilder.DropForeignKey(
                name: "FK_DocumentSequences_document_categories_CategoryId",
                table: "DocumentSequences");

            migrationBuilder.DropForeignKey(
                name: "FK_file_references_document_versions_version_id",
                table: "file_references");

            migrationBuilder.DropForeignKey(
                name: "FK_user_roles_users_user_id",
                table: "user_roles");

            migrationBuilder.DropForeignKey(
                name: "FK_workflow_steps_workflow_templates_template_id",
                table: "workflow_steps");

            migrationBuilder.AddForeignKey(
                name: "FK_documents_document_categories_category_id",
                table: "documents",
                column: "category_id",
                principalTable: "document_categories",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_documents_users_owner_id",
                table: "documents",
                column: "owner_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_DocumentSequences_departments_DepartmentId",
                table: "DocumentSequences",
                column: "DepartmentId",
                principalTable: "departments",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_DocumentSequences_document_categories_CategoryId",
                table: "DocumentSequences",
                column: "CategoryId",
                principalTable: "document_categories",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_file_references_document_versions_version_id",
                table: "file_references",
                column: "version_id",
                principalTable: "document_versions",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_user_roles_users_user_id",
                table: "user_roles",
                column: "user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_workflow_steps_workflow_templates_template_id",
                table: "workflow_steps",
                column: "template_id",
                principalTable: "workflow_templates",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
