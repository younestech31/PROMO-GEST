using System.Security.Cryptography;
using System.Text.Json;
using PromoGest.Application.Interfaces;
using PromoGest.Contracts.Projects;
using PromoGest.Domain.Entities;
using PromoGest.Domain.Enums;
using PromoGest.Domain.Exceptions;
using PromoGest.Domain.Interfaces;

namespace PromoGest.Application.Services;

public sealed record ProjectDocumentDownload(
    Stream Content,
    string FileName,
    string ContentType);

public sealed class ProjectDocumentService
{
    public const long MaxDocumentBytes = 25L * 1024 * 1024;

    private static readonly IReadOnlyDictionary<string, string> AllowedTypes =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".png"] = "image/png",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".webp"] = "image/webp",
            [".doc"] = "application/msword",
            [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            [".xls"] = "application/vnd.ms-excel",
            [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            [".txt"] = "text/plain",
            [".csv"] = "text/csv"
        };

    private static readonly HashSet<string> AllowedCategories = new(StringComparer.Ordinal)
    {
        "Legal", "LandAndTitle", "Permits", "Plans", "Engineering",
        "Commercial", "Financial", "Correspondence", "Other"
    };

    private readonly IProjectDocumentRepository _documentRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IUserRepository _userRepository;
    private readonly IProjectFileStorage _fileStorage;
    private readonly IAuditWriter _auditWriter;
    private readonly IClock _clock;

    public ProjectDocumentService(
        IProjectDocumentRepository documentRepository,
        IProjectRepository projectRepository,
        IUserRepository userRepository,
        IProjectFileStorage fileStorage,
        IAuditWriter auditWriter,
        IClock clock)
    {
        _documentRepository = documentRepository;
        _projectRepository = projectRepository;
        _userRepository = userRepository;
        _fileStorage = fileStorage;
        _auditWriter = auditWriter;
        _clock = clock;
    }

    public async Task<IReadOnlyList<ProjectDocumentDto>> ListAsync(
        Guid actorUserId,
        Guid projectId,
        bool includeArchived,
        RequestMetadata metadata,
        CancellationToken ct = default)
    {
        var (actor, project, membership, permissions) = await RequireProjectAccessAsync(
            actorUserId, projectId, canWrite: false, metadata, ct);

        // P2-01: archived-document listings are restricted to administrators and
        // document managers. The default listing shows only active documents.
        if (includeArchived &&
            !actor.IsSystemAdministrator &&
            membership?.CanManageDocuments != true)
        {
            await _auditWriter.WriteAsync(
                AuditLog.Record(
                    _clock.UtcNow,
                    actor.Id,
                    actor.Username,
                    "ACCESS_DENIED",
                    AuditSeverity.Security,
                    "Project",
                    project.Id.ToString(),
                    $"Unauthorized archived-document list attempt by '{actor.Username}' on project '{project.Code}'.",
                    JsonSerializer.Serialize(new { projectId = project.Id, includeArchived, operation = "list-archived" }),
                    metadata.IpAddress,
                    metadata.UserAgent),
                ct);
            await _documentRepository.SaveChangesAsync(ct);
            throw new ForbiddenDomainException(
                "FILE_ARCHIVE_LIST_FORBIDDEN",
                "Listing archived documents requires document management permission.");
        }

        var files = await _documentRepository.ListProjectDocumentsAsync(projectId, includeArchived, ct);

        // A filtered Financial document is still a sensitive-read denial and must be audited.
        if (files.Any(item => string.Equals(item.File.Category, "Financial", StringComparison.Ordinal)) &&
            !CanAccessCategory(actor.IsSystemAdministrator, membership, forUpload: false, "Financial"))
        {
            await _auditWriter.WriteAsync(
                AuditLog.Record(
                    _clock.UtcNow,
                    actor.Id,
                    actor.Username,
                    "ACCESS_DENIED",
                    AuditSeverity.Security,
                    "Project",
                    project.Id.ToString(),
                    $"Unauthorized project financial-document list attempt by '{actor.Username}' on project '{project.Code}'.",
                    JsonSerializer.Serialize(new { projectId = project.Id, category = "Financial", operation = "list" }),
                    metadata.IpAddress,
                    metadata.UserAgent),
                ct);
            await _documentRepository.SaveChangesAsync(ct);
        }
        var canReadCustomerIdentity = CanReadCustomerIdentityDocuments(actor, permissions);
        var identityDocIds = canReadCustomerIdentity
            ? (IReadOnlySet<Guid>)new HashSet<Guid>()
            : await _documentRepository.ListCustomerIdentityDocumentIdsAsync(projectId, ct);

        return files
            .Where(item =>
                CanAccessCategory(actor.IsSystemAdministrator, membership, forUpload: false, item.File.Category) &&
                (canReadCustomerIdentity || (!item.File.IsCustomerIdentitySensitive && !identityDocIds.Contains(item.File.Id))))
            .Select(item => Map(item.File, item.UploadedByFullName))
            .ToList();
    }

    public async Task<ProjectDocumentDto> UploadAsync(
        Guid actorUserId,
        Guid projectId,
        Stream content,
        string originalFileName,
        string category,
        string? description,
        long declaredSize,
        RequestMetadata metadata,
        CancellationToken ct = default,
        bool isCustomerIdentitySensitive = true)
    {
        var (actor, project, membership, permissions) = await RequireProjectAccessAsync(
            actorUserId, projectId, canWrite: true, metadata, ct);
        if (isCustomerIdentitySensitive && !CanReadCustomerIdentityDocuments(actor, permissions))
            throw new ForbiddenDomainException("CUSTOMER_IDENTITY_DOCUMENT_ACCESS_DENIED", "Customer read permission is required to upload identity documents.");

        var normalizedCategory = (category ?? string.Empty).Trim();
        if (!AllowedCategories.Contains(normalizedCategory))
            throw new DomainException("FILE_CATEGORY_INVALID", "Select a valid document category.");

        if (!CanAccessCategory(actor.IsSystemAdministrator, membership, forUpload: true, normalizedCategory))
        {
            await _auditWriter.WriteAsync(
                AuditLog.Record(
                    _clock.UtcNow,
                    actor.Id,
                    actor.Username,
                    "ACCESS_DENIED",
                    AuditSeverity.Security,
                    "Project",
                    project.Id.ToString(),
                    $"Unauthorized project-document category upload ('{normalizedCategory}') by '{actor.Username}' on project '{project.Code}'.",
                    JsonSerializer.Serialize(new { projectId = project.Id, category = normalizedCategory, operation = "write" }),
                    metadata.IpAddress,
                    metadata.UserAgent),
                ct);
            await _documentRepository.SaveChangesAsync(ct);
            throw new ForbiddenDomainException(
                "FORBIDDEN_PROJECT_DOCUMENT_WRITE",
                "You do not have permission to upload documents in this category.");
        }

        if (description is not null && description.Trim().Length > 500)
            throw new DomainException("FILE_DESCRIPTION_TOO_LONG", "Document description must not exceed 500 characters.");

        var safeOriginalFileName = Path.GetFileName((originalFileName ?? string.Empty).Trim().Replace('\\', '/')) ?? string.Empty;
        safeOriginalFileName = new string(safeOriginalFileName.Where(character => !char.IsControl(character)).ToArray()).Trim();
        if (string.IsNullOrWhiteSpace(safeOriginalFileName))
            throw new DomainException("FILE_NAME_REQUIRED", "Original file name is required.");
        if (safeOriginalFileName.Length > 255)
            throw new DomainException("FILE_NAME_TOO_LONG", "Original file name must not exceed 255 characters.");

        var extension = Path.GetExtension(safeOriginalFileName);
        if (!AllowedTypes.TryGetValue(extension, out var detectedContentType))
            throw new DomainException("FILE_TYPE_NOT_ALLOWED", "This file type is not supported. Upload PDF, images, Office documents, TXT, or CSV.");

        if (declaredSize <= 0)
            throw new DomainException("FILE_SIZE_INVALID", "Empty documents cannot be uploaded.");
        if (declaredSize > MaxDocumentBytes)
            throw new DomainException("FILE_SIZE_LIMIT_EXCEEDED", $"Document size cannot exceed {MaxDocumentBytes / (1024 * 1024)} MB.");

        var storedFile = await _fileStorage.SaveAsync(
            content,
            safeOriginalFileName,
            detectedContentType,
            normalizedCategory,
            description,
            StoredFileScope.Project,
            project.Id,
            actor.Id,
            MaxDocumentBytes,
            ct);
        storedFile.ClassifyNewUpload(isCustomerIdentitySensitive);

        try
        {
            var nowUtc = _clock.UtcNow;
            await _documentRepository.AddAsync(storedFile, ct);
            await _auditWriter.WriteAsync(
                AuditLog.Record(
                    nowUtc,
                    actor.Id,
                    actor.Username,
                    "PROJECT_DOCUMENT_UPLOADED",
                    AuditSeverity.Info,
                    "StoredFile",
                    storedFile.Id.ToString(),
                    $"Uploaded project document '{storedFile.OriginalFileName}' to '{project.Code}'.",
                    JsonSerializer.Serialize(new { projectId = project.Id, category = storedFile.Category, sizeBytes = storedFile.SizeBytes, identitySensitive = storedFile.IsCustomerIdentitySensitive }),
                    metadata.IpAddress,
                    metadata.UserAgent),
                ct);
        }
        catch
        {
            // No database save has been attempted yet, so this file cannot have a
            // committed metadata row from this operation.
            _fileStorage.Delete(storedFile);
            throw;
        }

        // A save failure can be an ambiguous commit (for example a lost database
        // acknowledgement). Preserve the bytes: deleting them here could destroy a
        // committed document. Unreferenced files need offline reconciliation.
        await _documentRepository.SaveChangesAsync(ct);

        return Map(storedFile, actor.FullName);
    }

    public async Task ReviewSensitivityAsync(
        Guid actorUserId, Guid projectId, Guid fileId,
        ReviewProjectDocumentSensitivityRequest request, RequestMetadata metadata,
        CancellationToken ct = default)
    {
        var (actor, project, _, _) = await RequireProjectAccessAsync(actorUserId, projectId, canWrite: true, metadata, ct);
        if (!actor.IsSystemAdministrator)
            throw new ForbiddenDomainException("FILE_SENSITIVITY_REVIEW_FORBIDDEN", "Only the system administrator can classify legacy documents.");
        var file = await _documentRepository.GetProjectDocumentAsync(project.Id, fileId, ct)
            ?? throw new NotFoundDomainException("PROJECT_DOCUMENT_NOT_FOUND", "Project document was not found.");
        if (request.ExpectedConcurrencyStamp == Guid.Empty || request.ExpectedConcurrencyStamp != file.ConcurrencyStamp)
            throw new ConflictDomainException("CONCURRENCY_CONFLICT", "The document changed after it was loaded. Reload before reviewing it.");
        if (!request.IsCustomerIdentitySensitive.HasValue)
            throw new DomainException("FILE_SENSITIVITY_CLASSIFICATION_REQUIRED", "A sensitivity classification is required.");
        if (!request.IsCustomerIdentitySensitive.Value && await _documentRepository.IsCustomerIdentityDocumentAsync(project.Id, file.Id, ct))
            throw new ConflictDomainException("FILE_IDENTITY_LINKED", "A linked customer identity document cannot be classified as general.");

        var nowUtc = _clock.UtcNow;
        file.ReviewLegacySensitivity(request.IsCustomerIdentitySensitive.Value, nowUtc);
        await _auditWriter.WriteAsync(AuditLog.Record(nowUtc, actor.Id, actor.Username,
            "PROJECT_DOCUMENT_SENSITIVITY_REVIEWED", AuditSeverity.Security, "StoredFile", file.Id.ToString(),
            "Reviewed the sensitivity of a legacy project document.",
            JsonSerializer.Serialize(new { projectId, fileId, identitySensitive = file.IsCustomerIdentitySensitive }),
            metadata.IpAddress, metadata.UserAgent), ct);
        await _documentRepository.SaveChangesAsync(ct);
    }

    // P2-01: metadata edit (description, retention class, category reclassification).
    public async Task<ProjectDocumentDto> UpdateMetadataAsync(
        Guid actorUserId,
        Guid projectId,
        Guid fileId,
        UpdateProjectDocumentMetadataRequest request,
        RequestMetadata metadata,
        CancellationToken ct = default)
    {
        var (actor, project, membership, permissions) = await RequireProjectAccessAsync(
            actorUserId, projectId, canWrite: true, metadata, ct);
        var file = await _documentRepository.GetProjectDocumentAsync(project.Id, fileId, ct)
            ?? throw new NotFoundDomainException("PROJECT_DOCUMENT_NOT_FOUND", "Project document was not found.");

        if (file.ConcurrencyStamp != request.ExpectedConcurrencyStamp)
            throw new ConflictDomainException(
                "FILE_STALE_METADATA_UPDATE",
                "The document changed after it was loaded. Reload before updating its metadata.");

        await EnsureNotCustomerIdentityAsync(actor, project, file, permissions, metadata, ct);

        if (request.Category is not null &&
            !string.Equals(request.Category, file.Category, StringComparison.Ordinal))
        {
            if (file.LifecycleState == StoredFileLifecycleState.Archived)
                throw new ConflictDomainException(
                    "FILE_ARCHIVED_METADATA_FROZEN",
                    "Archived documents cannot be reclassified. Restore the document first.");

            if (!AllowedCategories.Contains(request.Category))
                throw new DomainException("FILE_CATEGORY_INVALID", "Invalid document category.");

            // P2-01 reclassification gate: the target category's read gate must be
            // satisfiable by the actor before the category can change.
            if (!CanAccessCategory(actor.IsSystemAdministrator, membership, forUpload: false, request.Category))
            {
                await _auditWriter.WriteAsync(AuditLog.Record(_clock.UtcNow, actor.Id, actor.Username,
                    "FILE_RECLASSIFY_DENIED", AuditSeverity.Security, "StoredFile", file.Id.ToString(),
                    $"Denied reclassification of '{file.OriginalFileName}' from '{file.Category}' to '{request.Category}'.",
                    JsonSerializer.Serialize(new
                    {
                        projectId = project.Id,
                        fileId = file.Id,
                        fromCategory = file.Category,
                        toCategory = request.Category
                    }),
                    metadata.IpAddress, metadata.UserAgent), ct);
                await _documentRepository.SaveChangesAsync(ct);
                throw new ForbiddenDomainException(
                    "FILE_RECLASSIFY_DENIED",
                    "You do not have permission to reclassify documents into the requested category.");
            }
        }

        var nowUtc = _clock.UtcNow;
        var previousCategory = file.Category;
        var previousDescription = file.Description;
        var previousRetentionClass = file.RetentionClass;

        file.UpdateMetadata(request.Description, request.RetentionClass, nowUtc);
        if (request.Category is not null &&
            !string.Equals(request.Category, previousCategory, StringComparison.Ordinal))
        {
            file.Reclassify(request.Category, nowUtc);
        }

        await _auditWriter.WriteAsync(AuditLog.Record(nowUtc, actor.Id, actor.Username,
            "FILE_METADATA_UPDATED", AuditSeverity.Security, "StoredFile", file.Id.ToString(),
            $"Updated the metadata of project document '{file.OriginalFileName}'.",
            JsonSerializer.Serialize(new
            {
                projectId = project.Id,
                fileId = file.Id,
                previousCategory,
                newCategory = file.Category,
                previousDescription,
                newDescription = file.Description,
                previousRetentionClass,
                newRetentionClass = file.RetentionClass
            }),
            metadata.IpAddress, metadata.UserAgent), ct);
        await _documentRepository.SaveChangesAsync(ct);

        var uploaderName = await ResolveUserFullNameAsync(file.UploadedByUserId, ct);
        return Map(file, uploaderName);
    }

    // P2-01: soft archive. File bytes remain on disk and are never deleted.
    public async Task<ProjectDocumentDto> ArchiveAsync(
        Guid actorUserId,
        Guid projectId,
        Guid fileId,
        ArchiveProjectDocumentRequest request,
        RequestMetadata metadata,
        CancellationToken ct = default)
        => await ApplyLifecycleAsync(
            actorUserId, projectId, fileId, request.ExpectedConcurrencyStamp, request.Reason,
            isArchive: true, metadata, ct);

    // P2-01: restore. One restore per archive episode; history is append-only in audit_logs.
    public async Task<ProjectDocumentDto> RestoreAsync(
        Guid actorUserId,
        Guid projectId,
        Guid fileId,
        RestoreProjectDocumentRequest request,
        RequestMetadata metadata,
        CancellationToken ct = default)
        => await ApplyLifecycleAsync(
            actorUserId, projectId, fileId, request.ExpectedConcurrencyStamp, request.Reason,
            isArchive: false, metadata, ct);

    private async Task<ProjectDocumentDto> ApplyLifecycleAsync(
        Guid actorUserId,
        Guid projectId,
        Guid fileId,
        Guid expectedConcurrencyStamp,
        string? reason,
        bool isArchive,
        RequestMetadata metadata,
        CancellationToken ct)
    {
        var (actor, project, membership, permissions) = await RequireProjectAccessAsync(
            actorUserId, projectId, canWrite: true, metadata, ct);
        var file = await _documentRepository.GetProjectDocumentAsync(project.Id, fileId, ct)
            ?? throw new NotFoundDomainException("PROJECT_DOCUMENT_NOT_FOUND", "Project document was not found.");

        if (file.ConcurrencyStamp != expectedConcurrencyStamp)
            throw new ConflictDomainException(
                "FILE_STALE_METADATA_UPDATE",
                "The document changed after it was loaded. Reload before changing its lifecycle.");

        await EnsureNotCustomerIdentityAsync(actor, project, file, permissions, metadata, ct);

        if (!CanAccessCategory(actor.IsSystemAdministrator, membership, forUpload: false, file.Category))
        {
            await _auditWriter.WriteAsync(AuditLog.Record(_clock.UtcNow, actor.Id, actor.Username,
                isArchive ? "FILE_ARCHIVE_DENIED" : "FILE_RESTORE_DENIED",
                AuditSeverity.Security, "StoredFile", file.Id.ToString(),
                $"Denied {(isArchive ? "archive" : "restore")} of document '{file.OriginalFileName}' in category '{file.Category}'.",
                JsonSerializer.Serialize(new { projectId = project.Id, fileId = file.Id, category = file.Category }),
                metadata.IpAddress, metadata.UserAgent), ct);
            await _documentRepository.SaveChangesAsync(ct);
            throw new ForbiddenDomainException(
                isArchive ? "FILE_ARCHIVE_DENIED" : "FILE_RESTORE_DENIED",
                "You do not have permission to change the lifecycle of documents in this category.");
        }

        var nowUtc = _clock.UtcNow;
        if (isArchive)
            file.Archive(actor.Id, reason, nowUtc);
        else
            file.Restore(actor.Id, reason, nowUtc);

        await _auditWriter.WriteAsync(AuditLog.Record(nowUtc, actor.Id, actor.Username,
            isArchive ? "FILE_ARCHIVED" : "FILE_RESTORED",
            AuditSeverity.Security, "StoredFile", file.Id.ToString(),
            $"{(isArchive ? "Archived" : "Restored")} project document '{file.OriginalFileName}'.",
            JsonSerializer.Serialize(new { projectId = project.Id, fileId = file.Id, reason }),
            metadata.IpAddress, metadata.UserAgent), ct);
        await _documentRepository.SaveChangesAsync(ct);

        var uploaderName = await ResolveUserFullNameAsync(file.UploadedByUserId, ct);
        return Map(file, uploaderName);
    }

    private async Task EnsureNotCustomerIdentityAsync(
        User actor,
        Project project,
        StoredFile file,
        IReadOnlyList<string> permissions,
        RequestMetadata metadata,
        CancellationToken ct)
    {
        if (CanReadCustomerIdentityDocuments(actor, permissions))
            return;
        if (!file.IsCustomerIdentitySensitive &&
            !await _documentRepository.IsCustomerIdentityDocumentAsync(project.Id, file.Id, ct))
            return;

        await _auditWriter.WriteAsync(AuditLog.Record(_clock.UtcNow, actor.Id, actor.Username,
            "ACCESS_DENIED", AuditSeverity.Security, "StoredFile", file.Id.ToString(),
            $"Customer read permission is required to manage identity document '{file.OriginalFileName}'.",
            JsonSerializer.Serialize(new { projectId = project.Id, fileId = file.Id }),
            metadata.IpAddress, metadata.UserAgent), ct);
        await _documentRepository.SaveChangesAsync(ct);
        throw new ForbiddenDomainException(
            "PROJECT_DOCUMENT_ACCESS_DENIED",
            "Customer read permission is required to access identity documents.");
    }

    private async Task<string> ResolveUserFullNameAsync(Guid userId, CancellationToken ct)
        => (await _userRepository.GetByIdWithRolesAsync(userId, ct))?.FullName ?? string.Empty;

    public async Task<ProjectDocumentDownload> GetDownloadAsync(
        Guid actorUserId,
        Guid projectId,
        Guid fileId,
        RequestMetadata metadata,
        CancellationToken ct = default)
    {
        var (actor, project, membership, permissions) = await RequireProjectAccessAsync(
            actorUserId, projectId, canWrite: false, metadata, ct);
        var file = await _documentRepository.GetProjectDocumentAsync(project.Id, fileId, ct)
            ?? throw new NotFoundDomainException("PROJECT_DOCUMENT_NOT_FOUND", "Project document was not found.");

        var categoryAllowed = CanAccessCategory(actor.IsSystemAdministrator, membership, forUpload: false, file.Category);
        var isBlockedIdentityDocument = !CanReadCustomerIdentityDocuments(actor, permissions) &&
            (file.IsCustomerIdentitySensitive || await _documentRepository.IsCustomerIdentityDocumentAsync(project.Id, file.Id, ct));

        if (!categoryAllowed || isBlockedIdentityDocument)
        {
            await _auditWriter.WriteAsync(
                AuditLog.Record(
                    _clock.UtcNow,
                    actor.Id,
                    actor.Username,
                    "ACCESS_DENIED",
                    AuditSeverity.Security,
                    "StoredFile",
                    file.Id.ToString(),
                    $"Unauthorized project-document download attempt by '{actor.Username}' for '{file.OriginalFileName}' (category '{file.Category}') on project '{project.Code}'.",
                    JsonSerializer.Serialize(new { projectId = project.Id, fileId = file.Id, category = file.Category, identityPii = isBlockedIdentityDocument }),
                    metadata.IpAddress,
                    metadata.UserAgent),
                ct);
            await _documentRepository.SaveChangesAsync(ct);
            throw new ForbiddenDomainException(
                "PROJECT_DOCUMENT_ACCESS_DENIED",
                "You do not have permission to access this project document.");
        }

        var fullPath = _fileStorage.ResolveSafeFullPath(file);
        FileStream contentStream;
        try
        {
            contentStream = new FileStream(
                fullPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                81920,
                useAsync: true);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            await RecordIntegrityFailureAsync(
                actor, project, file, metadata,
                "The stored document content is missing from the local storage root.",
                ct);
            throw new NotFoundDomainException(
                "PROJECT_DOCUMENT_CONTENT_MISSING",
                "The stored document content is not available on the local server.");
        }

        try
        {
            if (contentStream.Length != file.SizeBytes)
            {
                await RecordIntegrityFailureAsync(actor, project, file, metadata, "Document size does not match its stored metadata.", ct);
                throw new ConflictDomainException("PROJECT_DOCUMENT_INTEGRITY_FAILED", "The document failed its integrity check and cannot be downloaded.");
            }

            var actualHash = await SHA256.HashDataAsync(contentStream, ct);
            var expectedHash = Convert.FromHexString(file.Sha256Checksum);
            if (!CryptographicOperations.FixedTimeEquals(actualHash, expectedHash))
            {
                await RecordIntegrityFailureAsync(actor, project, file, metadata, "Document SHA-256 checksum does not match its stored metadata.", ct);
                throw new ConflictDomainException("PROJECT_DOCUMENT_INTEGRITY_FAILED", "The document failed its integrity check and cannot be downloaded.");
            }

            // Return the same open handle that was verified, avoiding a path re-open race.
            contentStream.Position = 0;
            await _auditWriter.WriteAsync(
                AuditLog.Record(
                    _clock.UtcNow,
                    actor.Id,
                    actor.Username,
                    "PROJECT_DOCUMENT_DOWNLOADED",
                    AuditSeverity.Info,
                    "StoredFile",
                    file.Id.ToString(),
                    $"Downloaded project document '{file.OriginalFileName}' from '{project.Code}'.",
                    JsonSerializer.Serialize(new { projectId = project.Id, sizeBytes = file.SizeBytes }),
                    metadata.IpAddress,
                    metadata.UserAgent),
                ct);
            await _documentRepository.SaveChangesAsync(ct);

            return new ProjectDocumentDownload(contentStream, file.OriginalFileName, file.ContentType);
        }
        catch
        {
            await contentStream.DisposeAsync();
            throw;
        }
    }

    private async Task<(User Actor, Project Project, ProjectMember? Membership, IReadOnlyList<string> Permissions)> RequireProjectAccessAsync(
        Guid actorUserId,
        Guid projectId,
        bool canWrite,
        RequestMetadata metadata,
        CancellationToken ct)
    {
        var actor = await _userRepository.GetByIdWithRolesAsync(actorUserId, ct)
            ?? throw new UnauthorizedDomainException("AUTH_REQUIRED", "Authentication is required.");
        if (!actor.IsActive)
            throw new ForbiddenDomainException("AUTH_ACCOUNT_INACTIVE", "Account is inactive.");

        if (!actor.IsSystemAdministrator)
        {
            var accessMembership = await _projectRepository.GetMemberAsync(projectId, actorUserId, ct);
            if (accessMembership is null)
            {
                await _auditWriter.WriteAsync(
                    AuditLog.Record(
                        _clock.UtcNow,
                        actor.Id,
                        actor.Username,
                        "ACCESS_DENIED",
                        AuditSeverity.Security,
                        "Project",
                        projectId.ToString(),
                        $"Unauthorized project-document {(canWrite ? "upload" : "read")} attempt by '{actor.Username}'.",
                        JsonSerializer.Serialize(new { projectId, operation = canWrite ? "write" : "read" }),
                        metadata.IpAddress,
                        metadata.UserAgent),
                    ct);
                await _documentRepository.SaveChangesAsync(ct);
                throw new ForbiddenDomainException(
                    canWrite ? "FORBIDDEN_PROJECT_DOCUMENT_WRITE" : "PROJECT_DOCUMENT_ACCESS_DENIED",
                    "You do not have permission to access documents for this project.");
            }
        }

        var project = await _projectRepository.GetByIdWithMembersAsync(projectId, ct)
            ?? throw new NotFoundDomainException("PROJECT_NOT_FOUND", "Project not found.");

        var membership = project.Members.FirstOrDefault(member => member.UserId == actorUserId);
        var permissions = actor.IsSystemAdministrator
            ? Array.Empty<string>()
            : await _userRepository.GetEffectivePermissionsAsync(actorUserId, ct);

        var hasProjectMembership = membership is not null;
        var hasReadPermission = actor.IsSystemAdministrator ||
            permissions.Contains("files.read", StringComparer.OrdinalIgnoreCase);
        var hasWritePermission = actor.IsSystemAdministrator ||
            permissions.Contains("files.write", StringComparer.OrdinalIgnoreCase);
        var canAccess = (actor.IsSystemAdministrator || hasProjectMembership) && hasReadPermission &&
            (!canWrite || (hasWritePermission &&
                (actor.IsSystemAdministrator || membership?.CanManageDocuments == true)));

        if (!canAccess)
        {
            await _auditWriter.WriteAsync(
                AuditLog.Record(
                    _clock.UtcNow,
                    actor.Id,
                    actor.Username,
                    "ACCESS_DENIED",
                    AuditSeverity.Security,
                    "Project",
                    project.Id.ToString(),
                    $"Unauthorized project-document {(canWrite ? "upload" : "read")} attempt by '{actor.Username}' on project '{project.Code}'.",
                    JsonSerializer.Serialize(new { projectId, operation = canWrite ? "write" : "read" }),
                    metadata.IpAddress,
                    metadata.UserAgent),
                ct);
            await _documentRepository.SaveChangesAsync(ct);
            throw new ForbiddenDomainException(
                canWrite ? "FORBIDDEN_PROJECT_DOCUMENT_WRITE" : "PROJECT_DOCUMENT_ACCESS_DENIED",
                canWrite
                    ? "You do not have permission to upload documents to this project."
                    : "You do not have permission to view documents for this project.");
        }

        return (actor, project, membership, permissions);
    }

    private static bool CanReadCustomerIdentityDocuments(User actor, IReadOnlyList<string> permissions)
        => actor.IsSystemAdministrator ||
           permissions.Contains("customers.read", StringComparer.OrdinalIgnoreCase);

    private static bool CanAccessCategory(
        bool isSystemAdministrator,
        ProjectMember? membership,
        bool forUpload,
        string category)
    {
        if (!AllowedCategories.Contains(category))
            return false;

        if (isSystemAdministrator)
            return true;

        if (membership is null)
            return false;

        // P1-08 owner decision: reading is narrowed separately from management.
        // These read restrictions apply to every member, including ProjectManagers,
        // and are evaluated before the ProjectManager bypass below.
        //   - Financial reads require the explicit financial capability.
        //   - Permits reads require construction or document management.
        //   - Correspondence and Other reads require document management.
        // Upload behavior remains unchanged.
        if (!forUpload)
        {
            switch (category)
            {
                case "Financial":
                    return membership.CanViewFinancials;
                case "Permits":
                    return membership.CanManageConstruction || membership.CanManageDocuments;
                case "Correspondence":
                case "Other":
                    return membership.CanManageDocuments;
                default:
                    break;
            }
        }

        if (membership.RoleInProject == ProjectRole.ProjectManager)
            return true;

        return category switch
        {
            "Financial" => membership.CanViewFinancials,
            "Commercial" => membership.CanManageSales,
            "Engineering" or "Plans" => forUpload
                ? membership.CanManageConstruction
                : membership.CanManageConstruction || membership.CanManageDocuments,
            "Legal" or "LandAndTitle" => membership.CanManageDocuments,
            "Permits" or "Correspondence" or "Other" => forUpload,
            _ => false
        };
    }

    private async Task RecordIntegrityFailureAsync(
        User actor,
        Project project,
        StoredFile file,
        RequestMetadata metadata,
        string reason,
        CancellationToken ct)
    {
        await _auditWriter.WriteAsync(
            AuditLog.Record(
                _clock.UtcNow,
                actor.Id,
                actor.Username,
                "PROJECT_DOCUMENT_INTEGRITY_FAILED",
                AuditSeverity.Security,
                "StoredFile",
                file.Id.ToString(),
                reason,
                JsonSerializer.Serialize(new { projectId = project.Id, fileId = file.Id }),
                metadata.IpAddress,
                metadata.UserAgent),
            ct);
        await _documentRepository.SaveChangesAsync(ct);
    }

    // ===== P2-02 typed document links (DocumentLink) =====
    // A link is not a permission: every read path re-applies the full file-read
    // gate set (membership, files.read, category, sensitivity) before exposing
    // link metadata, and link rows are retired only by audited supersede.

    public async Task<DocumentLinkDto> CreateLinkAsync(
        Guid actorUserId,
        Guid projectId,
        Guid fileId,
        CreateDocumentLinkRequest request,
        RequestMetadata metadata,
        CancellationToken ct = default)
    {
        var (actor, project, membership, permissions) = await RequireProjectAccessAsync(
            actorUserId, projectId, canWrite: true, metadata, ct);
        var file = await _documentRepository.GetProjectDocumentAsync(project.Id, fileId, ct)
            ?? throw new NotFoundDomainException("PROJECT_DOCUMENT_NOT_FOUND", "Project document was not found.");

        // P2-02 §4: create = files.write + CanManageDocuments + the file's category
        // gate + (for PARTY_KYC) customers.read. The category gate uses the read
        // variant, matching the P2-01 management operations.
        if (!CanAccessCategory(actor.IsSystemAdministrator, membership, forUpload: false, file.Category))
        {
            await AuditDocumentLinkDeniedAsync(
                actor, project, file, "DOCUMENT_LINK_CREATE_DENIED",
                $"Category gate denied document-link creation by '{actor.Username}' for '{file.OriginalFileName}' (category '{file.Category}').",
                metadata, ct);
            throw new ForbiddenDomainException(
                "DOCUMENT_LINK_CREATE_DENIED",
                "You do not have permission to link documents in this category.");
        }

        if (string.Equals((request.LinkRole ?? string.Empty).Trim(), DocumentLink.RolePartyKyc, StringComparison.OrdinalIgnoreCase) &&
            !CanReadCustomerIdentityDocuments(actor, permissions))
        {
            await AuditDocumentLinkDeniedAsync(
                actor, project, file, "DOCUMENT_LINK_CREATE_DENIED",
                $"Customer read permission denied Party KYC link creation by '{actor.Username}'.",
                metadata, ct);
            throw new ForbiddenDomainException(
                "DOCUMENT_LINK_CREATE_DENIED",
                "Customer read permission is required to create Party KYC links.");
        }

        // P2-02 §8: the four contract/milestone/receipt FK columns exist but stay
        // inactive until their modules ship.
        if (request.SalesContractId is not null || request.ContractVersionId is not null ||
            request.MilestoneEvidenceId is not null || request.PaymentReceiptId is not null)
            throw new DomainException(
                "DOCUMENT_LINK_TARGET_UNSUPPORTED",
                "This link target belongs to a module that has not shipped yet.");

        // P2-02 §2: cross-project links are impossible.
        if (request.ReservationId is not null &&
            !await _documentRepository.ReservationBelongsToProjectAsync(request.ReservationId.Value, project.Id, ct))
            throw new DomainException(
                "DOCUMENT_LINK_TARGET_PROJECT_MISMATCH",
                "The link target does not belong to this project.");

        var link = DocumentLink.Create(
            Guid.NewGuid(),
            file.Id,
            project.Id,
            request.LinkRole,
            request.ReservationId,
            request.SalesContractId,
            request.ContractVersionId,
            request.MilestoneEvidenceId,
            request.PaymentReceiptId,
            request.PartyId,
            actor.Id,
            _clock.UtcNow);

        if (await _documentRepository.FindActiveLinkAsync(
                file.Id,
                link.LinkRole,
                link.ReservationId,
                link.SalesContractId,
                link.ContractVersionId,
                link.MilestoneEvidenceId,
                link.PaymentReceiptId,
                link.PartyId,
                ct) is not null)
            throw new ConflictDomainException(
                "DOCUMENT_LINK_EXISTS",
                "An active link with this role and target already exists.");

        await _documentRepository.AddLinkAsync(link, ct);
        await _auditWriter.WriteAsync(
            AuditLog.Record(
                _clock.UtcNow,
                actor.Id,
                actor.Username,
                "DOCUMENT_LINK_CREATED",
                AuditSeverity.Security,
                "DocumentLink",
                link.Id.ToString(),
                $"Created {link.LinkRole} link for document '{file.OriginalFileName}'.",
                JsonSerializer.Serialize(new
                {
                    projectId = project.Id,
                    fileId = file.Id,
                    linkId = link.Id,
                    linkRole = link.LinkRole,
                    reservationId = link.ReservationId,
                    partyId = link.PartyId
                }),
                metadata.IpAddress,
                metadata.UserAgent),
            ct);
        await _documentRepository.SaveChangesAsync(ct);

        return MapLink(link, file, await ResolveUserFullNameAsync(link.CreatedByUserId, ct));
    }

    public async Task<IReadOnlyList<DocumentLinkDto>> ListLinksAsync(
        Guid actorUserId,
        Guid projectId,
        Guid fileId,
        bool includeSuperseded,
        RequestMetadata metadata,
        CancellationToken ct = default)
    {
        var (actor, project, membership, permissions) = await RequireProjectAccessAsync(
            actorUserId, projectId, canWrite: false, metadata, ct);
        var file = await _documentRepository.GetProjectDocumentAsync(project.Id, fileId, ct)
            ?? throw new NotFoundDomainException("PROJECT_DOCUMENT_NOT_FOUND", "Project document was not found.");

        // P2-02 §5: link listing applies the full file-read gate set, including the
        // customer-identity sensitivity gate. A refusal leaks no file metadata.
        var isBlockedIdentityDocument = !CanReadCustomerIdentityDocuments(actor, permissions) &&
            (file.IsCustomerIdentitySensitive ||
             await _documentRepository.IsCustomerIdentityDocumentAsync(project.Id, file.Id, ct));
        if (!CanAccessCategory(actor.IsSystemAdministrator, membership, forUpload: false, file.Category) ||
            isBlockedIdentityDocument)
        {
            await AuditDocumentLinkDeniedAsync(
                actor, project, file, "DOCUMENT_LINK_ACCESS_DENIED",
                $"Unauthorized document-link list attempt by '{actor.Username}' for '{file.OriginalFileName}' (category '{file.Category}').",
                metadata, ct);
            throw new ForbiddenDomainException(
                "DOCUMENT_LINK_ACCESS_DENIED",
                "You do not have permission to view links for this project document.");
        }

        var links = await _documentRepository.ListLinksAsync(project.Id, file.Id, includeSuperseded, ct);
        return await MapLinksAsync(links, file, ct);
    }

    public async Task<IReadOnlyList<DocumentLinkDto>> ListLinksByTargetAsync(
        Guid actorUserId,
        Guid projectId,
        string? targetType,
        Guid? targetId,
        bool includeSuperseded,
        RequestMetadata metadata,
        CancellationToken ct = default)
    {
        var (actor, project, membership, permissions) = await RequireProjectAccessAsync(
            actorUserId, projectId, canWrite: false, metadata, ct);

        if ((targetType is null) != (targetId is null))
            throw new DomainException(
                "DOCUMENT_LINK_TARGET_INVALID",
                "Reverse lookup requires both a target type and a target id.");

        var links = await _documentRepository.ListLinksByTargetAsync(
            project.Id, includeSuperseded, targetType, targetId, ct);

        // Each resolved link re-applies the file gate set (P2-02 §5); hidden links
        // are dropped and the refusal is audited without leaking metadata.
        var canReadCustomerIdentity = CanReadCustomerIdentityDocuments(actor, permissions);
        var hiddenCount = 0;
        var result = new List<DocumentLinkDto>();
        foreach (var link in links)
        {
            var file = await _documentRepository.GetProjectDocumentAsync(project.Id, link.StoredFileId, ct);
            if (file is null)
                continue;
            var categoryAllowed = CanAccessCategory(
                actor.IsSystemAdministrator, membership, forUpload: false, file.Category);
            var isBlockedIdentityDocument = !canReadCustomerIdentity &&
                (file.IsCustomerIdentitySensitive ||
                 await _documentRepository.IsCustomerIdentityDocumentAsync(project.Id, file.Id, ct));
            if (!categoryAllowed || isBlockedIdentityDocument)
            {
                ++hiddenCount;
                continue;
            }

            result.Add(MapLink(link, file, await ResolveUserFullNameAsync(link.CreatedByUserId, ct)));
        }

        if (hiddenCount > 0)
        {
            await _auditWriter.WriteAsync(
                AuditLog.Record(
                    _clock.UtcNow,
                    actor.Id,
                    actor.Username,
                    "DOCUMENT_LINK_ACCESS_DENIED",
                    AuditSeverity.Security,
                    "DocumentLink",
                    project.Id.ToString(),
                    $"Unauthorized document-link reverse lookup by '{actor.Username}' on project '{project.Code}' ({hiddenCount} link(s) hidden).",
                    JsonSerializer.Serialize(new { projectId = project.Id, targetType, targetId, hiddenCount }),
                    metadata.IpAddress,
                    metadata.UserAgent),
                ct);
            await _documentRepository.SaveChangesAsync(ct);
        }

        return result;
    }

    public async Task<DocumentLinkDto> SupersedeLinkAsync(
        Guid actorUserId,
        Guid projectId,
        Guid fileId,
        Guid linkId,
        SupersedeDocumentLinkRequest request,
        RequestMetadata metadata,
        CancellationToken ct = default)
    {
        var (actor, project, membership, permissions) = await RequireProjectAccessAsync(
            actorUserId, projectId, canWrite: true, metadata, ct);
        var file = await _documentRepository.GetProjectDocumentAsync(project.Id, fileId, ct)
            ?? throw new NotFoundDomainException("PROJECT_DOCUMENT_NOT_FOUND", "Project document was not found.");

        // P2-02 §4: supersede carries the same gates as create, plus a reason.
        if (!CanAccessCategory(actor.IsSystemAdministrator, membership, forUpload: false, file.Category))
        {
            await AuditDocumentLinkDeniedAsync(
                actor, project, file, "DOCUMENT_LINK_ACCESS_DENIED",
                $"Category gate denied document-link supersede by '{actor.Username}' for '{file.OriginalFileName}' (category '{file.Category}').",
                metadata, ct);
            throw new ForbiddenDomainException(
                "DOCUMENT_LINK_ACCESS_DENIED",
                "You do not have permission to change links on documents in this category.");
        }

        var link = await _documentRepository.GetLinkAsync(project.Id, linkId, ct);
        if (link is null || link.StoredFileId != file.Id)
            throw new NotFoundDomainException("DOCUMENT_LINK_NOT_FOUND", "Document link was not found.");

        if (link.LinkRole == DocumentLink.RolePartyKyc &&
            !CanReadCustomerIdentityDocuments(actor, permissions))
        {
            await AuditDocumentLinkDeniedAsync(
                actor, project, file, "DOCUMENT_LINK_ACCESS_DENIED",
                $"Customer read permission denied Party KYC link supersede by '{actor.Username}'.",
                metadata, ct);
            throw new ForbiddenDomainException(
                "DOCUMENT_LINK_ACCESS_DENIED",
                "Customer read permission is required to change Party KYC links.");
        }

        link.Supersede(actor.Id, request.Reason, _clock.UtcNow);
        await _auditWriter.WriteAsync(
            AuditLog.Record(
                _clock.UtcNow,
                actor.Id,
                actor.Username,
                "DOCUMENT_LINK_SUPERSEDED",
                AuditSeverity.Security,
                "DocumentLink",
                link.Id.ToString(),
                $"Superseded {link.LinkRole} link on document '{file.OriginalFileName}'.",
                JsonSerializer.Serialize(new
                {
                    projectId = project.Id,
                    fileId = file.Id,
                    linkId = link.Id,
                    linkRole = link.LinkRole,
                    reason = link.SupersedeReason
                }),
                metadata.IpAddress,
                metadata.UserAgent),
            ct);
        await _documentRepository.SaveChangesAsync(ct);

        return MapLink(link, file, await ResolveUserFullNameAsync(link.CreatedByUserId, ct));
    }

    private async Task AuditDocumentLinkDeniedAsync(
        User actor,
        Project project,
        StoredFile file,
        string eventName,
        string summary,
        RequestMetadata metadata,
        CancellationToken ct)
    {
        await _auditWriter.WriteAsync(
            AuditLog.Record(
                _clock.UtcNow,
                actor.Id,
                actor.Username,
                eventName,
                AuditSeverity.Security,
                "DocumentLink",
                file.Id.ToString(),
                summary,
                JsonSerializer.Serialize(new { projectId = project.Id, fileId = file.Id }),
                metadata.IpAddress,
                metadata.UserAgent),
            ct);
        await _documentRepository.SaveChangesAsync(ct);
    }

    private async Task<IReadOnlyList<DocumentLinkDto>> MapLinksAsync(
        IReadOnlyList<DocumentLink> links,
        StoredFile file,
        CancellationToken ct)
    {
        var creatorNames = new Dictionary<Guid, string>();
        var mapped = new List<DocumentLinkDto>(links.Count);
        foreach (var link in links)
        {
            if (!creatorNames.TryGetValue(link.CreatedByUserId, out var name))
                creatorNames[link.CreatedByUserId] = name =
                    await ResolveUserFullNameAsync(link.CreatedByUserId, ct);
            mapped.Add(MapLink(link, file, name));
        }

        return mapped;
    }

    private static DocumentLinkDto MapLink(DocumentLink link, StoredFile file, string createdByFullName)
        => new(
            link.Id,
            link.ProjectId,
            link.StoredFileId,
            file.OriginalFileName,
            file.LifecycleState.ToString(),
            link.LinkRole,
            link.ReservationId,
            link.SalesContractId,
            link.ContractVersionId,
            link.MilestoneEvidenceId,
            link.PaymentReceiptId,
            link.PartyId,
            link.CreatedByUserId,
            createdByFullName,
            link.CreatedAtUtc,
            link.SupersededAtUtc,
            link.SupersededByUserId,
            link.SupersedeReason);

    private static ProjectDocumentDto Map(StoredFile file, string uploadedByFullName)
        => new(
            file.Id,
            file.OriginalFileName,
            file.Category,
            file.Description,
            file.ContentType,
            file.SizeBytes,
            file.Sha256Checksum,
            file.UploadedByUserId,
            uploadedByFullName,
            file.CreatedAtUtc,
            file.IsCustomerIdentitySensitive,
            file.RequiresSensitivityReview,
            file.ConcurrencyStamp,
            file.LifecycleState.ToString(),
            file.ArchivedAtUtc,
            file.RestoredAtUtc,
            file.RetentionClass);
}
