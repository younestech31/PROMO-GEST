using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PromoGest.Infrastructure.Persistence.Migrations;

public partial class DocumentLinks : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "document_links",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                stored_file_id = table.Column<Guid>(type: "uuid", nullable: false),
                project_id = table.Column<Guid>(type: "uuid", nullable: false),
                link_role = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                reservation_id = table.Column<Guid>(type: "uuid", nullable: true),
                sales_contract_id = table.Column<Guid>(type: "uuid", nullable: true),
                contract_version_id = table.Column<Guid>(type: "uuid", nullable: true),
                milestone_evidence_id = table.Column<Guid>(type: "uuid", nullable: true),
                payment_receipt_id = table.Column<Guid>(type: "uuid", nullable: true),
                party_id = table.Column<Guid>(type: "uuid", nullable: true),
                created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                concurrency_stamp = table.Column<Guid>(type: "uuid", nullable: false),
                superseded_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                superseded_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    supersede_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_document_links", x => x.id);
                table.ForeignKey(
                    name: "fk_document_links_parties_party_id",
                    column: x => x.party_id,
                    principalTable: "parties",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_document_links_project_sales_reservations_reservation_id",
                    column: x => x.reservation_id,
                    principalTable: "project_sales_reservations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_document_links_projects_project_id",
                    column: x => x.project_id,
                    principalTable: "projects",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_document_links_stored_files_stored_file_id",
                    column: x => x.stored_file_id,
                    principalTable: "stored_files",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_document_links_users_created_by_user_id",
                    column: x => x.created_by_user_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_document_links_users_superseded_by_user_id",
                    column: x => x.superseded_by_user_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.AddCheckConstraint(
            name: "ck_document_links_single_target",
            table: "document_links",
            sql: "(CASE WHEN reservation_id IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN sales_contract_id IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN contract_version_id IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN milestone_evidence_id IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN payment_receipt_id IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN party_id IS NOT NULL THEN 1 ELSE 0 END) = 1");

        migrationBuilder.AddCheckConstraint(
            name: "ck_document_links_role_target",
            table: "document_links",
            sql: "(link_role = 'HOLD_ATTACHMENT' AND reservation_id IS NOT NULL AND sales_contract_id IS NULL AND contract_version_id IS NULL AND milestone_evidence_id IS NULL AND payment_receipt_id IS NULL AND party_id IS NULL) OR (link_role = 'CONTRACT_ATTACHMENT' AND sales_contract_id IS NOT NULL AND reservation_id IS NULL AND contract_version_id IS NULL AND milestone_evidence_id IS NULL AND payment_receipt_id IS NULL AND party_id IS NULL) OR (link_role = 'CONTRACT_VERSION_ATTACHMENT' AND contract_version_id IS NOT NULL AND reservation_id IS NULL AND sales_contract_id IS NULL AND milestone_evidence_id IS NULL AND payment_receipt_id IS NULL AND party_id IS NULL) OR (link_role = 'MILESTONE_EVIDENCE' AND milestone_evidence_id IS NOT NULL AND reservation_id IS NULL AND sales_contract_id IS NULL AND contract_version_id IS NULL AND payment_receipt_id IS NULL AND party_id IS NULL) OR (link_role = 'RECEIPT_ATTACHMENT' AND payment_receipt_id IS NOT NULL AND reservation_id IS NULL AND sales_contract_id IS NULL AND contract_version_id IS NULL AND milestone_evidence_id IS NULL AND party_id IS NULL) OR (link_role = 'PARTY_KYC' AND party_id IS NOT NULL AND reservation_id IS NULL AND sales_contract_id IS NULL AND contract_version_id IS NULL AND milestone_evidence_id IS NULL AND payment_receipt_id IS NULL)");

        migrationBuilder.AddCheckConstraint(
            name: "ck_document_links_supersede_fields",
            table: "document_links",
            sql: "(superseded_at_utc IS NULL) = (superseded_by_user_id IS NULL) AND (superseded_at_utc IS NULL) = (supersede_reason IS NULL)");

        migrationBuilder.CreateIndex(
            name: "ix_document_links_created_by_user_id",
            table: "document_links",
            column: "created_by_user_id");

        migrationBuilder.CreateIndex(
            name: "ix_document_links_party_id",
            table: "document_links",
            column: "party_id");

        migrationBuilder.CreateIndex(
            name: "ix_document_links_project_id",
            table: "document_links",
            column: "project_id");

        migrationBuilder.CreateIndex(
            name: "ix_document_links_reservation_id",
            table: "document_links",
            column: "reservation_id");

        migrationBuilder.CreateIndex(
            name: "ix_document_links_stored_file_id",
            table: "document_links",
            column: "stored_file_id");

        migrationBuilder.CreateIndex(
            name: "ix_document_links_superseded_by_user_id",
            table: "document_links",
            column: "superseded_by_user_id");

        migrationBuilder.CreateIndex(
            name: "uq_document_links_active_contract_version",
            table: "document_links",
            columns: new[] { "stored_file_id", "link_role", "contract_version_id" },
            unique: true,
            filter: "superseded_at_utc IS NULL AND contract_version_id IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "uq_document_links_active_milestone_evidence",
            table: "document_links",
            columns: new[] { "stored_file_id", "link_role", "milestone_evidence_id" },
            unique: true,
            filter: "superseded_at_utc IS NULL AND milestone_evidence_id IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "uq_document_links_active_party",
            table: "document_links",
            columns: new[] { "stored_file_id", "link_role", "party_id" },
            unique: true,
            filter: "superseded_at_utc IS NULL AND party_id IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "uq_document_links_active_payment_receipt",
            table: "document_links",
            columns: new[] { "stored_file_id", "link_role", "payment_receipt_id" },
            unique: true,
            filter: "superseded_at_utc IS NULL AND payment_receipt_id IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "uq_document_links_active_reservation",
            table: "document_links",
            columns: new[] { "stored_file_id", "link_role", "reservation_id" },
            unique: true,
            filter: "superseded_at_utc IS NULL AND reservation_id IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "uq_document_links_active_sales_contract",
            table: "document_links",
            columns: new[] { "stored_file_id", "link_role", "sales_contract_id" },
            unique: true,
            filter: "superseded_at_utc IS NULL AND sales_contract_id IS NOT NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Link rows are durable business metadata: dropping them would orphan files
        // from their reservation/Party targets and discard supersede history. Permit
        // rollback only while the additive table is empty.
        migrationBuilder.Sql("""
            DO $guard$
            BEGIN
                IF EXISTS (SELECT 1 FROM document_links) THEN
                    RAISE EXCEPTION 'Cannot roll back DocumentLinks while document link records exist; use an explicit data-preserving recovery procedure.'
                        USING ERRCODE = '55000';
                END IF;
            END $guard$;
            """);

        migrationBuilder.DropTable(
            name: "document_links");
    }
}
