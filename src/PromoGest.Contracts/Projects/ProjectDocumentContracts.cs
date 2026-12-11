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
