using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PromoGest.Infrastructure.Persistence.Migrations;

public partial class StoredFileMetadataLifecycle : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "archive_reason",
            table: "stored_files",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "archived_at_utc",
            table: "stored_files",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "archived_by_user_id",
            table: "stored_files",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "lifecycle_state",
            table: "stored_files",
            type: "character varying(32)",
            maxLength: 32,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "restore_reason",
            table: "stored_files",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "restored_at_utc",
            table: "stored_files",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "restored_by_user_id",
            table: "stored_files",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "retention_class",
            table: "stored_files",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        // P2-01: backfill every existing upload as an active document.
        migrationBuilder.Sql("""
            UPDATE stored_files
            SET lifecycle_state = 'Active'
            WHERE lifecycle_state IS NULL;
            """);

        migrationBuilder.AlterColumn<string>(
            name: "lifecycle_state",
            table: "stored_files",
            type: "character varying(32)",
            maxLength: 32,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(32)",
            oldMaxLength: 32,
            oldNullable: true);

        migrationBuilder.AddCheckConstraint(
            name: "ck_stored_files_archive_fields",
            table: "stored_files",
            sql: "lifecycle_state <> 'Archived' OR (archived_at_utc IS NOT NULL AND archived_by_user_id IS NOT NULL AND archive_reason IS NOT NULL)");

        migrationBuilder.AddCheckConstraint(
            name: "ck_stored_files_lifecycle_state",
            table: "stored_files",
            sql: "lifecycle_state IN ('Active', 'Archived')");

        migrationBuilder.AddCheckConstraint(
            name: "ck_stored_files_restore_fields",
            table: "stored_files",
            sql: "restored_at_utc IS NULL OR (restored_by_user_id IS NOT NULL AND restore_reason IS NOT NULL)");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Never make a previously archived file visible by silently dropping its lifecycle
        // state. A rollback after P2-01 metadata has been used requires an explicit,
        // data-preserving recovery/reconciliation procedure rather than EF Down.
        migrationBuilder.Sql("""
            DO $$
            BEGIN
                IF EXISTS (
                    SELECT 1
                    FROM stored_files
                    WHERE lifecycle_state <> 'Active'
                       OR retention_class IS NOT NULL
                       OR archived_at_utc IS NOT NULL
                       OR archived_by_user_id IS NOT NULL
                       OR archive_reason IS NOT NULL
                       OR restored_at_utc IS NOT NULL
                       OR restored_by_user_id IS NOT NULL
                       OR restore_reason IS NOT NULL
                ) THEN
                    RAISE EXCEPTION 'Cannot roll back StoredFileMetadataLifecycle while K-Min lifecycle metadata exists; use an explicit data-preserving recovery procedure.'
                        USING ERRCODE = '55000';
                END IF;
            END $$;
            """);

        migrationBuilder.DropCheckConstraint(
            name: "ck_stored_files_archive_fields",
            table: "stored_files");

        migrationBuilder.DropCheckConstraint(
            name: "ck_stored_files_lifecycle_state",
            table: "stored_files");

        migrationBuilder.DropCheckConstraint(
            name: "ck_stored_files_restore_fields",
            table: "stored_files");

        migrationBuilder.DropColumn(
            name: "archive_reason",
            table: "stored_files");

        migrationBuilder.DropColumn(
            name: "archived_at_utc",
            table: "stored_files");

        migrationBuilder.DropColumn(
            name: "archived_by_user_id",
            table: "stored_files");

        migrationBuilder.DropColumn(
            name: "lifecycle_state",
            table: "stored_files");

        migrationBuilder.DropColumn(
            name: "restore_reason",
            table: "stored_files");

        migrationBuilder.DropColumn(
            name: "restored_at_utc",
            table: "stored_files");

        migrationBuilder.DropColumn(
            name: "restored_by_user_id",
            table: "stored_files");

        migrationBuilder.DropColumn(
            name: "retention_class",
            table: "stored_files");
    }
}
