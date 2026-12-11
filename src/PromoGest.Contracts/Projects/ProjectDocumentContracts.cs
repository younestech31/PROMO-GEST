namespace PromoGest.Contracts.Projects;

public sealed record UploadProjectDocumentRequest(bool? IsCustomerIdentitySensitive);

public sealed record ReviewProjectDocumentSensitivityRequest(bool? IsCustomerIdentitySensitive, Guid ExpectedConcurrencyStamp);

public sealed record UpdateProjectDocumentMetadataRequest(string? Description, string? Category, string? RetentionClass, Guid ExpectedConcurrencyStamp);

public sealed record ArchiveProjectDocumentRequest(string? Reason, Guid ExpectedConcurrencyStamp);

public sealed record RestoreProjectDocumentRequest(string? Reason, Guid ExpectedConcurrencyStamp);

public sealed record ProjectDocumentDto(
    Guid Id,
    string OriginalFileName,
    string Category,
    string? Description,
    string ContentType,
    long SizeBytes,
    string Sha256Checksum,
    Guid UploadedByUserId,
    string UploadedByFullName,
    DateTimeOffset CreatedAtUtc,
    bool IsCustomerIdentitySensitive,
    bool RequiresSensitivityReview,
    Guid ConcurrencyStamp,
    string LifecycleState,
    DateTimeOffset? ArchivedAtUtc,
    DateTimeOffset? RestoredAtUtc,
    string? RetentionClass);

// P2-02: typed document links. Exactly one target id must be present; the role
// decides which typed target is valid.
public sealed record CreateDocumentLinkRequest(
    string? LinkRole,
    Guid? ReservationId,
    Guid? SalesContractId,
    Guid? ContractVersionId,
    Guid? MilestoneEvidenceId,
    Guid? PaymentReceiptId,
    Guid? PartyId);

public sealed record SupersedeDocumentLinkRequest(string? Reason);

public sealed record DocumentLinkDto(
    Guid Id,
    Guid ProjectId,
    Guid StoredFileId,
    string StoredFileName,
    string StoredFileLifecycleState,
    string LinkRole,
    Guid? ReservationId,
    Guid? SalesContractId,
    Guid? ContractVersionId,
    Guid? MilestoneEvidenceId,
    Guid? PaymentReceiptId,
    Guid? PartyId,
    Guid CreatedByUserId,
    string CreatedByFullName,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? SupersededAtUtc,
    Guid? SupersededByUserId,
    string? SupersedeReason);
