using PromoGest.Domain.Common;
using PromoGest.Domain.Enums;
using PromoGest.Domain.Exceptions;

namespace PromoGest.Domain.Entities;

public sealed class AuditLog
{
    private AuditLog() { }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public Guid? ActorUserId { get; private set; }
    public string? ActorUsername { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public AuditSeverity Severity { get; private set; }
    public string? TargetEntityType { get; private set; }
    public string? TargetEntityId { get; private set; }
    public string Summary { get; private set; } = string.Empty;
    public string? MetadataJson { get; private set; }
    public string? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }

    public static AuditLog Record(
        DateTimeOffset occurredAtUtc,
        Guid? actorUserId,
        string? actorUsername,
        string eventType,
        AuditSeverity severity,
        string? targetEntityType,
        string? targetEntityId,
        string summary,
        string? metadataJson = null,
        string? ipAddress = null,
        string? userAgent = null)
    {
        return new AuditLog
        {
            Id = Guid.NewGuid(),
            OccurredAtUtc = occurredAtUtc,
            ActorUserId = actorUserId,
            ActorUsername = SanitizeAndTruncate(actorUsername, 64),
            EventType = (SanitizeAndTruncate(eventType, 64) ?? "UNKNOWN").ToUpperInvariant(),
            Severity = severity,
            TargetEntityType = SanitizeAndTruncate(targetEntityType, 64),
            TargetEntityId = SanitizeAndTruncate(targetEntityId, 64),
            Summary = SanitizeAndTruncate(summary, 500) ?? string.Empty,
            MetadataJson = metadataJson,
            IpAddress = SanitizeAndTruncate(ipAddress, 64),
            UserAgent = SanitizeAndTruncate(userAgent, 300)
        };
    }

    internal static string? SanitizeAndTruncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var cleaned = value.Trim()
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal);

        return cleaned.Length <= maxLength ? cleaned : cleaned[..maxLength];
    }
}

public sealed class SystemSetting : BaseEntity
{
    private SystemSetting() { }

    public string Key { get; private set; } = string.Empty;
    public string Value { get; private set; } = string.Empty;
    public string Category { get; private set; } = "General";
    public bool IsEncrypted { get; private set; }
    public string? Description { get; private set; }

    public static SystemSetting Create(
        string key,
        string value,
        string category,
        bool isEncrypted,
        string? description,
        DateTimeOffset nowUtc)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new DomainException("SETTING_KEY_REQUIRED", "Setting key is required.");

        return new SystemSetting
        {
            Id = Guid.NewGuid(),
            Key = key.Trim(),
            Value = value,
            Category = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim(),
            IsEncrypted = isEncrypted,
            Description = description,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };
    }

    public void UpdateValue(string value, DateTimeOffset nowUtc)
    {
        Value = value;
        Touch(nowUtc);
    }
}

public sealed class StoredFile : BaseEntity
{
    private StoredFile() { }

    public string OriginalFileName { get; private set; } = string.Empty;
    public string StoredRelativePath { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }
    public string Sha256Checksum { get; private set; } = string.Empty;
    public string Category { get; private set; } = "Other";
    public string? Description { get; private set; }
    public bool IsCustomerIdentitySensitive { get; private set; } = true;
    public bool RequiresSensitivityReview { get; private set; }
    public StoredFileScope Scope { get; private set; }
    public Guid? ProjectId { get; private set; }
    public Guid UploadedByUserId { get; private set; }
    public StoredFileLifecycleState LifecycleState { get; private set; } = StoredFileLifecycleState.Active;
    public string? RetentionClass { get; private set; }
    public DateTimeOffset? ArchivedAtUtc { get; private set; }
    public Guid? ArchivedByUserId { get; private set; }
    public string? ArchiveReason { get; private set; }
    public DateTimeOffset? RestoredAtUtc { get; private set; }
    public Guid? RestoredByUserId { get; private set; }
    public string? RestoreReason { get; private set; }

    // Called before a new file is persisted. Unspecified uploads remain restricted.
    public void ClassifyNewUpload(bool isIdentity) => IsCustomerIdentitySensitive = isIdentity;

    public void ReviewLegacySensitivity(bool isIdentity, DateTimeOffset nowUtc)
    {
        if (LifecycleState == StoredFileLifecycleState.Archived)
            throw new ConflictDomainException("FILE_ARCHIVED_METADATA_FROZEN", "Archived documents cannot change sensitivity classification. Restore the document first.");
        if (!RequiresSensitivityReview)
            throw new ConflictDomainException("FILE_SENSITIVITY_ALREADY_REVIEWED", "This document has already been classified.");
        IsCustomerIdentitySensitive = isIdentity;
        RequiresSensitivityReview = false;
        Touch(nowUtc);
    }

    // P2-01: description and retention-class edits. Bytes metadata is never touched here.
    public void UpdateMetadata(string? description, string? retentionClass, DateTimeOffset nowUtc)
    {
        if (description is not null && description.Trim().Length > 500)
            throw new DomainException("FILE_DESCRIPTION_TOO_LONG", "Document description must not exceed 500 characters.");
        if (retentionClass is not null && retentionClass.Trim().Length > 64)
            throw new DomainException("FILE_RETENTION_CLASS_INVALID", "Retention class must not exceed 64 characters.");
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        RetentionClass = string.IsNullOrWhiteSpace(retentionClass) ? null : retentionClass.Trim();
        Touch(nowUtc);
    }

    // P2-01: category reclassification. The caller enforces the target-category capability gate.
    public void Reclassify(string category, DateTimeOffset nowUtc)
    {
        if (LifecycleState == StoredFileLifecycleState.Archived)
            throw new ConflictDomainException("FILE_ARCHIVED_METADATA_FROZEN", "Archived documents cannot be reclassified. Restore the document first.");
        if (string.IsNullOrWhiteSpace(category) || category.Trim().Length > 40)
            throw new DomainException("FILE_CATEGORY_INVALID", "A valid document category is required.");
        Category = category.Trim();
        Touch(nowUtc);
    }

    // P2-01: soft archive. File bytes stay on disk and are never rewritten.
    public void Archive(Guid actorUserId, string? reason, DateTimeOffset nowUtc)
    {
        if (LifecycleState == StoredFileLifecycleState.Archived)
            throw new ConflictDomainException("FILE_ALREADY_ARCHIVED", "This document is already archived.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
            throw new DomainException("FILE_ARCHIVE_REASON_REQUIRED", "An archive reason is required.");
        LifecycleState = StoredFileLifecycleState.Archived;
        ArchivedAtUtc = nowUtc;
        ArchivedByUserId = actorUserId;
        ArchiveReason = reason.Trim();
        Touch(nowUtc);
    }

    // P2-01: restore. One restore per archive episode; history is append-only in audit_logs.
    public void Restore(Guid actorUserId, string? reason, DateTimeOffset nowUtc)
    {
        if (LifecycleState != StoredFileLifecycleState.Archived)
            throw new ConflictDomainException("FILE_NOT_ARCHIVED", "Only archived documents can be restored.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
            throw new DomainException("FILE_RESTORE_REASON_REQUIRED", "A restore reason is required.");
        LifecycleState = StoredFileLifecycleState.Active;
        RestoredAtUtc = nowUtc;
        RestoredByUserId = actorUserId;
        RestoreReason = reason.Trim();
        Touch(nowUtc);
    }

    public static StoredFile Create(
        string originalFileName,
        string storedRelativePath,
        string contentType,
        long sizeBytes,
        string sha256Checksum,
        string category,
        string? description,
        StoredFileScope scope,
        Guid? projectId,
        Guid uploadedByUserId,
        DateTimeOffset nowUtc)
    {
        if (string.IsNullOrWhiteSpace(originalFileName))
            throw new DomainException("FILE_NAME_REQUIRED", "Original file name is required.");
        if (string.IsNullOrWhiteSpace(storedRelativePath))
            throw new DomainException("FILE_PATH_REQUIRED", "Stored relative path is required.");
        if (sizeBytes <= 0)
            throw new DomainException("FILE_SIZE_INVALID", "Stored file size must be greater than zero.");
        if (string.IsNullOrWhiteSpace(sha256Checksum) ||
            sha256Checksum.Length != 64 ||
            !sha256Checksum.All(Uri.IsHexDigit))
            throw new DomainException("FILE_CHECKSUM_INVALID", "Valid SHA-256 checksum is required.");
        if (string.IsNullOrWhiteSpace(category) || category.Trim().Length > 40)
            throw new DomainException("FILE_CATEGORY_INVALID", "A valid document category is required.");
        if (description is not null && description.Trim().Length > 500)
            throw new DomainException("FILE_DESCRIPTION_TOO_LONG", "Document description must not exceed 500 characters.");

        var safeName = Path.GetFileName(originalFileName.Trim().Replace('\\', '/'));
        safeName = new string(safeName.Where(character => !char.IsControl(character)).ToArray()).Trim();
        if (string.IsNullOrWhiteSpace(safeName))
            throw new DomainException("FILE_NAME_REQUIRED", "Original file name is required.");
        if (safeName.Length > 255)
            throw new DomainException("FILE_NAME_TOO_LONG", "Original file name must not exceed 255 characters.");

        return new StoredFile
        {
            Id = Guid.NewGuid(),
            OriginalFileName = safeName,
            StoredRelativePath = storedRelativePath.Trim(),
            ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType.Trim(),
            SizeBytes = sizeBytes,
            Sha256Checksum = sha256Checksum.ToLowerInvariant(),
            Category = category.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            Scope = scope,
            ProjectId = projectId,
            UploadedByUserId = uploadedByUserId,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };
    }
}

// P2-02: structured, typed document links. One real FK column per allowed target
// type, guarded by a single-target CHECK — deliberately not a weak polymorphic
// (entity_type, entity_id) pair. A link is not a permission: reaching the file
// through a link always re-applies the full file-read gate set.
public sealed class DocumentLink : BaseEntity
{
    public const int MaxSupersedeReasonLength = 500;

    public const string RoleHoldAttachment = "HOLD_ATTACHMENT";
    public const string RoleContractAttachment = "CONTRACT_ATTACHMENT";
    public const string RoleContractVersionAttachment = "CONTRACT_VERSION_ATTACHMENT";
    public const string RoleMilestoneEvidence = "MILESTONE_EVIDENCE";
    public const string RoleReceiptAttachment = "RECEIPT_ATTACHMENT";
    public const string RolePartyKyc = "PARTY_KYC";

    private DocumentLink() { }

    public Guid StoredFileId { get; private set; }
    public Guid ProjectId { get; private set; }
    public string LinkRole { get; private set; } = string.Empty;
    public Guid? ReservationId { get; private set; }
    public Guid? SalesContractId { get; private set; }
    public Guid? ContractVersionId { get; private set; }
    public Guid? MilestoneEvidenceId { get; private set; }
    public Guid? PaymentReceiptId { get; private set; }
    public Guid? PartyId { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset? SupersededAtUtc { get; private set; }
    public Guid? SupersededByUserId { get; private set; }
    public string? SupersedeReason { get; private set; }

    public bool IsSuperseded => SupersededAtUtc is not null;

    public static DocumentLink Create(
        Guid id,
        Guid storedFileId,
        Guid projectId,
        string? linkRole,
        Guid? reservationId,
        Guid? salesContractId,
        Guid? contractVersionId,
        Guid? milestoneEvidenceId,
        Guid? paymentReceiptId,
        Guid? partyId,
        Guid createdByUserId,
        DateTimeOffset nowUtc)
    {
        var role = (linkRole ?? string.Empty).Trim().ToUpperInvariant();
        if (!IsKnownRole(role))
            throw new DomainException(
                "DOCUMENT_LINK_ROLE_UNKNOWN",
                "Unknown document link role.");

        var targets = new[]
        {
            reservationId, salesContractId, contractVersionId,
            milestoneEvidenceId, paymentReceiptId, partyId
        };
        if (targets.Count(target => target is not null) != 1)
            throw new DomainException(
                "DOCUMENT_LINK_TARGET_INVALID",
                "A document link must reference exactly one typed target.");

        // Role↔target pairing is structural: the role decides which typed FK is used.
        var paired =
            (role == RoleHoldAttachment && reservationId is not null) ||
            (role == RoleContractAttachment && salesContractId is not null) ||
            (role == RoleContractVersionAttachment && contractVersionId is not null) ||
            (role == RoleMilestoneEvidence && milestoneEvidenceId is not null) ||
            (role == RoleReceiptAttachment && paymentReceiptId is not null) ||
            (role == RolePartyKyc && partyId is not null);
        if (!paired)
            throw new DomainException(
                "DOCUMENT_LINK_TARGET_INVALID",
                "The link role does not match the typed target.");

        return new DocumentLink
        {
            Id = id,
            StoredFileId = storedFileId,
            ProjectId = projectId,
            LinkRole = role,
            ReservationId = reservationId,
            SalesContractId = salesContractId,
            ContractVersionId = contractVersionId,
            MilestoneEvidenceId = milestoneEvidenceId,
            PaymentReceiptId = paymentReceiptId,
            PartyId = partyId,
            CreatedByUserId = createdByUserId,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };
    }

    public static bool IsKnownRole(string role) =>
        role is RoleHoldAttachment or RoleContractAttachment or RoleContractVersionAttachment
            or RoleMilestoneEvidence or RoleReceiptAttachment or RolePartyKyc;

    // Link retirement is an explicit audited supersede; rows are never deleted.
    public void Supersede(Guid actorUserId, string? reason, DateTimeOffset nowUtc)
    {
        if (IsSuperseded)
            throw new ConflictDomainException(
                "DOCUMENT_LINK_ALREADY_SUPERSEDED",
                "This document link has already been superseded.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > MaxSupersedeReasonLength)
            throw new DomainException(
                "DOCUMENT_LINK_SUPERSEDE_REASON_REQUIRED",
                "A supersede reason is required.");

        SupersededAtUtc = nowUtc;
        SupersededByUserId = actorUserId;
        SupersedeReason = reason.Trim();
        Touch(nowUtc);
    }
}

public sealed class UserSession
{
    private UserSession() { }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UserId { get; private set; }
    public User User { get; private set; } = null!;
    public string TokenHash { get; private set; } = string.Empty;
    public Guid SecurityStamp { get; private set; }
    public Guid ConcurrencyStamp { get; private set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset LastSeenAtUtc { get; private set; }
    public string? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }
    public bool IsRevoked { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public static UserSession Create(
        Guid userId,
        string tokenHash,
        Guid securityStamp,
        DateTimeOffset createdAtUtc,
        DateTimeOffset expiresAtUtc,
        string? ipAddress,
        string? userAgent)
    {
        return new UserSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = tokenHash,
            SecurityStamp = securityStamp,
            ConcurrencyStamp = Guid.NewGuid(),
            CreatedAtUtc = createdAtUtc,
            ExpiresAtUtc = expiresAtUtc,
            LastSeenAtUtc = createdAtUtc,
            IpAddress = AuditLog.SanitizeAndTruncate(ipAddress, 64),
            UserAgent = AuditLog.SanitizeAndTruncate(userAgent, 300),
            IsRevoked = false
        };
    }

    public bool IsValid(DateTimeOffset nowUtc)
        => !IsRevoked && ExpiresAtUtc > nowUtc;

    public bool IsValid(DateTimeOffset nowUtc, TimeSpan idleTimeout)
        => IsValid(nowUtc) && nowUtc - LastSeenAtUtc < idleTimeout;

    public bool IsIdleExpired(DateTimeOffset nowUtc, TimeSpan idleTimeout)
        => !IsRevoked && ExpiresAtUtc > nowUtc && nowUtc - LastSeenAtUtc >= idleTimeout;

    public void Touch(DateTimeOffset nowUtc)
    {
        LastSeenAtUtc = nowUtc;
        ConcurrencyStamp = Guid.NewGuid();
    }

    public void Revoke(DateTimeOffset nowUtc)
    {
        if (IsRevoked)
            return;

        IsRevoked = true;
        RevokedAtUtc = nowUtc;
        ConcurrencyStamp = Guid.NewGuid();
    }
}
