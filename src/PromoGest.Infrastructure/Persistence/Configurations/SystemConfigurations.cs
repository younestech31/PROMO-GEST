using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PromoGest.Domain.Entities;

namespace PromoGest.Infrastructure.Persistence.Configurations;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("audit_logs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.OccurredAtUtc).HasColumnName("occurred_at_utc").IsRequired();
        builder.Property(x => x.ActorUserId).HasColumnName("actor_user_id");
        builder.Property(x => x.ActorUsername).HasColumnName("actor_username").HasMaxLength(64);
        builder.Property(x => x.EventType).HasColumnName("event_type").HasMaxLength(64).IsRequired();
        builder.Property(x => x.Severity).HasColumnName("severity").HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(x => x.TargetEntityType).HasColumnName("target_entity_type").HasMaxLength(64);
        builder.Property(x => x.TargetEntityId).HasColumnName("target_entity_id").HasMaxLength(64);
        builder.Property(x => x.Summary).HasColumnName("summary").HasMaxLength(500).IsRequired();
        builder.Property(x => x.MetadataJson).HasColumnName("metadata_json").HasColumnType("jsonb");
        builder.Property(x => x.IpAddress).HasColumnName("ip_address").HasMaxLength(64);
        builder.Property(x => x.UserAgent).HasColumnName("user_agent").HasMaxLength(300);

        builder.HasIndex(x => x.OccurredAtUtc).HasDatabaseName("ix_audit_logs_occurred_at_utc");
        builder.HasIndex(x => x.EventType).HasDatabaseName("ix_audit_logs_event_type");
    }
}

public sealed class SystemSettingConfiguration : IEntityTypeConfiguration<SystemSetting>
{
    public void Configure(EntityTypeBuilder<SystemSetting> builder)
    {
        builder.ToTable("system_settings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.Key).HasColumnName("key").HasMaxLength(120).IsRequired();
        builder.Property(x => x.Value).HasColumnName("value").HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Category).HasColumnName("category").HasMaxLength(64).IsRequired();
        builder.Property(x => x.IsEncrypted).HasColumnName("is_encrypted").IsRequired();
        builder.Property(x => x.Description).HasColumnName("description").HasMaxLength(300);
        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc").IsRequired();
        builder.Property(x => x.ConcurrencyStamp).HasColumnName("concurrency_stamp").IsConcurrencyToken().IsRequired();

        builder.HasIndex(x => x.Key).IsUnique().HasDatabaseName("ux_system_settings_key");
    }
}

public sealed class StoredFileConfiguration : IEntityTypeConfiguration<StoredFile>
{
    public void Configure(EntityTypeBuilder<StoredFile> builder)
    {
        builder.ToTable("stored_files", table =>
        {
            table.HasCheckConstraint("ck_stored_files_size_positive", "size_bytes > 0");
            table.HasCheckConstraint("ck_stored_files_review_restricted", "NOT requires_sensitivity_review OR is_customer_identity_sensitive");
            table.HasCheckConstraint(
                "ck_stored_files_category",
                "category IN ('Legal', 'LandAndTitle', 'Permits', 'Plans', 'Engineering', 'Commercial', 'Financial', 'Correspondence', 'Other')");
            table.HasCheckConstraint(
                "ck_stored_files_lifecycle_state",
                "lifecycle_state IN ('Active', 'Archived')");
            table.HasCheckConstraint(
                "ck_stored_files_archive_fields",
                "lifecycle_state <> 'Archived' OR (archived_at_utc IS NOT NULL AND archived_by_user_id IS NOT NULL AND archive_reason IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_stored_files_restore_fields",
                "restored_at_utc IS NULL OR (restored_by_user_id IS NOT NULL AND restore_reason IS NOT NULL)");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.OriginalFileName).HasColumnName("original_file_name").HasMaxLength(255).IsRequired();
        builder.Property(x => x.StoredRelativePath).HasColumnName("stored_relative_path").HasMaxLength(500).IsRequired();
        builder.Property(x => x.ContentType).HasColumnName("content_type").HasMaxLength(120).IsRequired();
        builder.Property(x => x.Category).HasColumnName("category").HasMaxLength(40).IsRequired();
        builder.Property(x => x.Description).HasColumnName("description").HasMaxLength(500);
        builder.Property(x => x.IsCustomerIdentitySensitive).HasColumnName("is_customer_identity_sensitive").IsRequired();
        builder.Property(x => x.RequiresSensitivityReview).HasColumnName("requires_sensitivity_review").IsRequired();
        builder.Property(x => x.SizeBytes).HasColumnName("size_bytes").IsRequired();
        builder.Property(x => x.Sha256Checksum).HasColumnName("sha256_checksum").HasMaxLength(64).IsRequired();
        builder.Property(x => x.Scope).HasColumnName("scope").HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.LifecycleState).HasColumnName("lifecycle_state").HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.RetentionClass).HasColumnName("retention_class").HasMaxLength(64);
        builder.Property(x => x.ArchivedAtUtc).HasColumnName("archived_at_utc");
        builder.Property(x => x.ArchivedByUserId).HasColumnName("archived_by_user_id");
        builder.Property(x => x.ArchiveReason).HasColumnName("archive_reason").HasMaxLength(500);
        builder.Property(x => x.RestoredAtUtc).HasColumnName("restored_at_utc");
        builder.Property(x => x.RestoredByUserId).HasColumnName("restored_by_user_id");
        builder.Property(x => x.RestoreReason).HasColumnName("restore_reason").HasMaxLength(500);
        builder.Property(x => x.ProjectId).HasColumnName("project_id");
        builder.Property(x => x.UploadedByUserId).HasColumnName("uploaded_by_user_id").IsRequired();
        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc").IsRequired();
        builder.Property(x => x.ConcurrencyStamp).HasColumnName("concurrency_stamp").IsConcurrencyToken().IsRequired();

        builder.HasIndex(x => x.StoredRelativePath).IsUnique().HasDatabaseName("ux_stored_files_relative_path");
        builder.HasIndex(x => x.ProjectId).HasDatabaseName("ix_stored_files_project_id");
        builder.HasIndex(x => x.UploadedByUserId).HasDatabaseName("ix_stored_files_uploaded_by_user_id");

        builder.HasOne<Project>()
            .WithMany()
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UploadedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("user_sessions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(x => x.TokenHash).HasColumnName("token_hash").HasMaxLength(64).IsRequired();
        builder.Property(x => x.SecurityStamp).HasColumnName("security_stamp").IsRequired();
        builder.Property(x => x.ConcurrencyStamp).HasColumnName("concurrency_stamp").IsConcurrencyToken().IsRequired();
        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.ExpiresAtUtc).HasColumnName("expires_at_utc").IsRequired();
        builder.Property(x => x.LastSeenAtUtc).HasColumnName("last_seen_at_utc").IsRequired();
        builder.Property(x => x.IpAddress).HasColumnName("ip_address").HasMaxLength(64);
        builder.Property(x => x.UserAgent).HasColumnName("user_agent").HasMaxLength(300);
        builder.Property(x => x.IsRevoked).HasColumnName("is_revoked").IsRequired();
        builder.Property(x => x.RevokedAtUtc).HasColumnName("revoked_at_utc");

        builder.HasIndex(x => x.TokenHash).IsUnique().HasDatabaseName("ux_user_sessions_token_hash");
        builder.HasIndex(x => x.UserId).HasDatabaseName("ix_user_sessions_user_id");

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

// P2-02: typed document links. Exactly one typed target column is populated;
// the role↔target pairing is enforced twice (domain factory + DB CHECK).
public sealed class DocumentLinkConfiguration : IEntityTypeConfiguration<DocumentLink>
{
    public void Configure(EntityTypeBuilder<DocumentLink> builder)
    {
        builder.ToTable("document_links", table =>
        {
            table.HasCheckConstraint(
                "ck_document_links_single_target",
                "(CASE WHEN reservation_id IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN sales_contract_id IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN contract_version_id IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN milestone_evidence_id IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN payment_receipt_id IS NOT NULL THEN 1 ELSE 0 END + CASE WHEN party_id IS NOT NULL THEN 1 ELSE 0 END) = 1");
            table.HasCheckConstraint(
                "ck_document_links_role_target",
                "(link_role = 'HOLD_ATTACHMENT' AND reservation_id IS NOT NULL AND sales_contract_id IS NULL AND contract_version_id IS NULL AND milestone_evidence_id IS NULL AND payment_receipt_id IS NULL AND party_id IS NULL) OR (link_role = 'CONTRACT_ATTACHMENT' AND sales_contract_id IS NOT NULL AND reservation_id IS NULL AND contract_version_id IS NULL AND milestone_evidence_id IS NULL AND payment_receipt_id IS NULL AND party_id IS NULL) OR (link_role = 'CONTRACT_VERSION_ATTACHMENT' AND contract_version_id IS NOT NULL AND reservation_id IS NULL AND sales_contract_id IS NULL AND milestone_evidence_id IS NULL AND payment_receipt_id IS NULL AND party_id IS NULL) OR (link_role = 'MILESTONE_EVIDENCE' AND milestone_evidence_id IS NOT NULL AND reservation_id IS NULL AND sales_contract_id IS NULL AND contract_version_id IS NULL AND payment_receipt_id IS NULL AND party_id IS NULL) OR (link_role = 'RECEIPT_ATTACHMENT' AND payment_receipt_id IS NOT NULL AND reservation_id IS NULL AND sales_contract_id IS NULL AND contract_version_id IS NULL AND milestone_evidence_id IS NULL AND party_id IS NULL) OR (link_role = 'PARTY_KYC' AND party_id IS NOT NULL AND reservation_id IS NULL AND sales_contract_id IS NULL AND contract_version_id IS NULL AND milestone_evidence_id IS NULL AND payment_receipt_id IS NULL)");
            table.HasCheckConstraint(
                "ck_document_links_supersede_fields",
                "(superseded_at_utc IS NULL) = (superseded_by_user_id IS NULL) AND (superseded_at_utc IS NULL) = (supersede_reason IS NULL)");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.StoredFileId).HasColumnName("stored_file_id").IsRequired();
        builder.Property(x => x.ProjectId).HasColumnName("project_id").IsRequired();
        builder.Property(x => x.LinkRole).HasColumnName("link_role").HasMaxLength(64).IsRequired();
        builder.Property(x => x.ReservationId).HasColumnName("reservation_id");
        builder.Property(x => x.SalesContractId).HasColumnName("sales_contract_id");
        builder.Property(x => x.ContractVersionId).HasColumnName("contract_version_id");
        builder.Property(x => x.MilestoneEvidenceId).HasColumnName("milestone_evidence_id");
        builder.Property(x => x.PaymentReceiptId).HasColumnName("payment_receipt_id");
        builder.Property(x => x.PartyId).HasColumnName("party_id");
        builder.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id").IsRequired();
        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc").IsRequired();
        builder.Property(x => x.ConcurrencyStamp).HasColumnName("concurrency_stamp").IsConcurrencyToken().IsRequired();
        builder.Property(x => x.SupersededAtUtc).HasColumnName("superseded_at_utc");
        builder.Property(x => x.SupersededByUserId).HasColumnName("superseded_by_user_id");
        builder.Property(x => x.SupersedeReason).HasColumnName("supersede_reason").HasMaxLength(500);

        // One active link per (file, role, target); superseded rows stay as history.
        // PostgreSQL multi-column UNIQUE treats NULLs as distinct, so the single
        // (file, role, 6-target) index of P2-02 §2 would not block duplicates while
        // five target columns are NULL. It is realized as six target-scoped partial
        // unique indexes — identical semantics (unique per active (file, role, target)),
        // fully modeled in EF (filters), with no raw-SQL divergence.
        builder.HasIndex(x => new { x.StoredFileId, x.LinkRole, x.ReservationId })
            .IsUnique()
            .HasFilter("superseded_at_utc IS NULL AND reservation_id IS NOT NULL")
            .HasDatabaseName("uq_document_links_active_reservation");
        builder.HasIndex(x => new { x.StoredFileId, x.LinkRole, x.SalesContractId })
            .IsUnique()
            .HasFilter("superseded_at_utc IS NULL AND sales_contract_id IS NOT NULL")
            .HasDatabaseName("uq_document_links_active_sales_contract");
        builder.HasIndex(x => new { x.StoredFileId, x.LinkRole, x.ContractVersionId })
            .IsUnique()
            .HasFilter("superseded_at_utc IS NULL AND contract_version_id IS NOT NULL")
            .HasDatabaseName("uq_document_links_active_contract_version");
        builder.HasIndex(x => new { x.StoredFileId, x.LinkRole, x.MilestoneEvidenceId })
            .IsUnique()
            .HasFilter("superseded_at_utc IS NULL AND milestone_evidence_id IS NOT NULL")
            .HasDatabaseName("uq_document_links_active_milestone_evidence");
        builder.HasIndex(x => new { x.StoredFileId, x.LinkRole, x.PaymentReceiptId })
            .IsUnique()
            .HasFilter("superseded_at_utc IS NULL AND payment_receipt_id IS NOT NULL")
            .HasDatabaseName("uq_document_links_active_payment_receipt");
        builder.HasIndex(x => new { x.StoredFileId, x.LinkRole, x.PartyId })
            .IsUnique()
            .HasFilter("superseded_at_utc IS NULL AND party_id IS NOT NULL")
            .HasDatabaseName("uq_document_links_active_party");

        builder.HasIndex(x => x.StoredFileId).HasDatabaseName("ix_document_links_stored_file_id");
        builder.HasIndex(x => x.ProjectId).HasDatabaseName("ix_document_links_project_id");
        builder.HasIndex(x => x.ReservationId).HasDatabaseName("ix_document_links_reservation_id");
        builder.HasIndex(x => x.PartyId).HasDatabaseName("ix_document_links_party_id");
        builder.HasIndex(x => x.CreatedByUserId).HasDatabaseName("ix_document_links_created_by_user_id");
        builder.HasIndex(x => x.SupersededByUserId).HasDatabaseName("ix_document_links_superseded_by_user_id");

        builder.HasOne<StoredFile>()
            .WithMany()
            .HasForeignKey(x => x.StoredFileId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Project>()
            .WithMany()
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
        // Only reservation and party FKs are active; the four contract/milestone/
        // receipt columns are plain typed columns until their modules ship (P2-02 §8).
        builder.HasOne<ProjectSalesReservation>()
            .WithMany()
            .HasForeignKey(x => x.ReservationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Party>()
            .WithMany()
            .HasForeignKey(x => x.PartyId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.SupersededByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
