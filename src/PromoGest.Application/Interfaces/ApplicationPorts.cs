using System.IO;
using PromoGest.Domain.Entities;
using PromoGest.Domain.Enums;

namespace PromoGest.Application.Interfaces;

public interface IPasswordHasher
{
    string HashPassword(string plainTextPassword);
    bool VerifyPassword(string plainTextPassword, string passwordHash);
}

public interface ISessionTokenGenerator
{
    string GenerateOpaqueToken();
    string HashToken(string opaqueToken);
}

public interface IAuditWriter
{
    Task WriteAsync(AuditLog entry, CancellationToken ct = default);
}

public interface IInstallationRepository
{
    Task<OrganizationSettings?> GetOrganizationSettingsAsync(CancellationToken ct = default);
    Task<bool> IsInitializedAsync(CancellationToken ct = default);
    Task<bool> HasSystemAdministratorAsync(CancellationToken ct = default);
    Task<Role?> GetRoleByCodeAsync(string code, CancellationToken ct = default);
    Task<IReadOnlyList<Role>> GetRolesAsync(CancellationToken ct = default);
    Task AddOrganizationSettingsAsync(OrganizationSettings settings, CancellationToken ct = default);
    Task AddUserAsync(User user, CancellationToken ct = default);
    Task AddUserRoleAsync(UserRole userRole, CancellationToken ct = default);
    Task ExecuteInSerializableTransactionAsync(Func<CancellationToken, Task> action, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IUserRepository
{
    Task<User?> GetByIdWithRolesAsync(Guid userId, CancellationToken ct = default);
    Task<User?> GetSystemAdministratorAsync(CancellationToken ct = default);
    Task<User?> GetByUsernameOrEmailWithRolesAsync(string usernameOrEmail, CancellationToken ct = default);
    // Reload and hold the user row until the callback and its writes commit.
    // The callback returns its audit ID so a retry after an ambiguous commit can detect success.
    Task<bool> ExecuteWithUserLockAsync(User user, Func<CancellationToken, Task<Guid>> action, CancellationToken ct = default);
    Task<IReadOnlyList<User>> ListUsersWithRolesAsync(CancellationToken ct = default);
    Task<bool> ExistsUsernameOrEmailAsync(string username, string email, Guid? excludeUserId = null, CancellationToken ct = default);
    Task<IReadOnlyList<Role>> GetRolesByCodesAsync(IEnumerable<string> roleCodes, CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetEffectivePermissionsAsync(Guid userId, CancellationToken ct = default);
    Task AddUserAsync(User user, CancellationToken ct = default);
    Task ReplaceUserRolesAsync(Guid userId, IEnumerable<UserRole> newRoles, CancellationToken ct = default);
    Task AddSessionAsync(UserSession session, CancellationToken ct = default);
    Task<UserSession?> GetSessionByTokenHashAsync(string tokenHash, CancellationToken ct = default);
    // A concurrent activity touch must not fail the request, but revocation must still win.
    Task<bool> TryTouchSessionAsync(UserSession session, User user, DateTimeOffset nowUtc, TimeSpan idleTimeout, CancellationToken ct = default);
    Task<IReadOnlyList<UserSession>> ListSessionsByUserAsync(Guid userId, CancellationToken ct = default);
    Task<UserSession?> GetSessionByIdAsync(Guid userId, Guid sessionId, CancellationToken ct = default);
    Task RevokeAllUserSessionsAsync(Guid userId, DateTimeOffset revokedAtUtc, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public readonly record struct ProjectStructureCounts(int BuildingsCount, int UnitsCount);

public sealed record ProjectRepositoryPage(IReadOnlyList<Project> Items, int TotalCount);

public interface IProjectRepository
{
    Task<Project?> GetByIdWithMembersAsync(Guid projectId, CancellationToken ct = default);
    Task<bool> ExistsCodeAsync(string normalizedCode, CancellationToken ct = default);
    Task<IReadOnlyList<Project>> ListAllWithMembersAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Project>> ListAllWithMembersAsync(string? query, ProjectStatus? status, CancellationToken ct = default);
    Task<IReadOnlyList<Project>> ListForUserWithMembersAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<Project>> ListForUserWithMembersAsync(Guid userId, string? query, ProjectStatus? status, CancellationToken ct = default);
    Task<ProjectRepositoryPage> ListAllWithMembersPageAsync(string? query, ProjectStatus? status, int skip, int take, CancellationToken ct = default);
    Task<ProjectRepositoryPage> ListForUserWithMembersPageAsync(Guid userId, string? query, ProjectStatus? status, int skip, int take, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, ProjectStructureCounts>> GetStructureCountsByProjectIdsAsync(IReadOnlyCollection<Guid> projectIds, CancellationToken ct = default);
    Task<ProjectMember?> GetMemberAsync(Guid projectId, Guid userId, CancellationToken ct = default);
    Task AddProjectAsync(Project project, CancellationToken ct = default);
    Task AddMemberAsync(ProjectMember member, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IProjectStructureRepository
{
    Task<IReadOnlyList<Building>> ListBuildingsByProjectAsync(Guid projectId, CancellationToken ct = default);
    Task<IReadOnlyList<BuildingFloor>> ListFloorsByProjectAsync(Guid projectId, CancellationToken ct = default);
    Task<IReadOnlyList<PropertyUnit>> ListUnitsByProjectAsync(Guid projectId, CancellationToken ct = default);
    Task<Building?> GetBuildingAsync(Guid buildingId, CancellationToken ct = default);
    Task<BuildingFloor?> GetFloorAsync(Guid floorId, CancellationToken ct = default);
    Task<bool> ExistsBuildingCodeAsync(Guid projectId, string normalizedCode, CancellationToken ct = default);
    Task<bool> ExistsBuildingCodeAsync(Guid projectId, string normalizedCode, Guid? excludeBuildingId, CancellationToken ct = default);
    Task<bool> ExistsFloorNumberAsync(Guid buildingId, int floorNumber, CancellationToken ct = default);
    Task<bool> ExistsFloorNumberAsync(Guid buildingId, int floorNumber, Guid? excludeFloorId, CancellationToken ct = default);
    Task<bool> ExistsUnitNumberAsync(
        Guid floorId,
        string normalizedUnitNumber,
        Guid? excludeUnitId = null,
        CancellationToken ct = default);
    Task<PropertyUnit?> GetPropertyUnitForUpdateAsync(
        Guid floorId,
        Guid unitId,
        CancellationToken ct = default);
    Task AddBuildingAsync(Building building, CancellationToken ct = default);
    Task AddFloorAsync(BuildingFloor floor, CancellationToken ct = default);
    Task AddPropertyUnitAsync(PropertyUnit unit, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public sealed record ProjectSalesReservationListItem(
    ProjectSalesReservation Reservation,
    string UnitNumber,
    string CustomerName);

public interface IProjectSalesReservationRepository
{
    Task<IReadOnlyList<ProjectSalesReservationListItem>> ListByProjectAsync(Guid projectId, CancellationToken ct = default);
    Task<ProjectSalesReservation?> GetByProjectAsync(Guid projectId, Guid reservationId, CancellationToken ct = default);
    Task<PropertyUnit?> GetPropertyUnitForProjectAsync(Guid projectId, Guid propertyUnitId, CancellationToken ct = default);
    Task<IReadOnlyList<ProjectSalesReservation>> ListDueForExpiryAsync(DateTimeOffset nowUtc, int limit, CancellationToken ct = default);

    /// <summary>Tracked read used to queue the ADR-0018 suspension review on active holds.</summary>
    Task<IReadOnlyList<ProjectSalesReservation>> ListTrackedActiveAsync(Guid projectId, CancellationToken ct = default);
    Task AddAsync(ProjectSalesReservation reservation, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
    // Used only by the isolated expiry worker after a rolled-back concurrency conflict.
    void DiscardTrackedChanges();
}

public interface IAuditQueryRepository
{
    Task<IReadOnlyList<AuditLog>> ListRecentAsync(int limit, CancellationToken ct = default);
}

public sealed record ProjectDocumentListItem(StoredFile File, string UploadedByFullName);

public interface IProjectDocumentRepository
{
    Task<IReadOnlyList<ProjectDocumentListItem>> ListProjectDocumentsAsync(Guid projectId, bool includeArchived, CancellationToken ct = default);
    Task<StoredFile?> GetProjectDocumentAsync(Guid projectId, Guid fileId, CancellationToken ct = default);
    Task<IReadOnlySet<Guid>> ListCustomerIdentityDocumentIdsAsync(Guid projectId, CancellationToken ct = default);
    Task<bool> IsCustomerIdentityDocumentAsync(Guid projectId, Guid fileId, CancellationToken ct = default);
    Task AddAsync(StoredFile file, CancellationToken ct = default);

    // P2-02 typed document links.
    Task AddLinkAsync(DocumentLink link, CancellationToken ct = default);
    Task<DocumentLink?> GetLinkAsync(Guid projectId, Guid linkId, CancellationToken ct = default);
    Task<IReadOnlyList<DocumentLink>> ListLinksAsync(Guid projectId, Guid fileId, bool includeSuperseded, CancellationToken ct = default);
    Task<IReadOnlyList<DocumentLink>> ListLinksByTargetAsync(Guid projectId, bool includeSuperseded, string? targetType, Guid? targetId, CancellationToken ct = default);
    Task<DocumentLink?> FindActiveLinkAsync(Guid fileId, string linkRole, Guid? reservationId, Guid? salesContractId, Guid? contractVersionId, Guid? milestoneEvidenceId, Guid? paymentReceiptId, Guid? partyId, CancellationToken ct = default);
    Task<bool> ReservationBelongsToProjectAsync(Guid reservationId, Guid projectId, CancellationToken ct = default);

    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IProjectFileStorage
{
    Task<StoredFile> SaveAsync(
        Stream content,
        string originalFileName,
        string contentType,
        string category,
        string? description,
        StoredFileScope scope,
        Guid? projectId,
        Guid uploadedByUserId,
        long maximumBytes,
        CancellationToken ct = default);
    string ResolveSafeFullPath(StoredFile storedFile);
    void Delete(StoredFile storedFile);
}

 
public interface IPartyRepository
{
    Task<Party?> GetByIdAsync(Guid partyId, CancellationToken ct = default);
    Task<IReadOnlyList<Party>> SearchDirectoryAsync(string normalizedPrefix, int limit, CancellationToken ct = default);
    Task AddAsync(Party party, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IProjectCustomerRepository
{
    Task<IReadOnlyList<ProjectCustomer>> ListByProjectAsync(Guid projectId, CancellationToken ct = default);
    Task<ProjectCustomer?> GetByProjectAsync(Guid projectId, Guid customerId, CancellationToken ct = default);
    Task<bool> ExistsDuplicateAsync(
        Guid projectId,
        string normalizedDisplayName,
        string normalizedPhone,
        Guid? excludeCustomerId = null,
        CancellationToken ct = default);
    Task<bool> ExistsPartyInProjectAsync(
        Guid projectId,
        Guid partyId,
        Guid? excludeCustomerId = null,
        CancellationToken ct = default);
    Task<bool> HasProjectCustomerIdentityCollisionAsync(
        Guid partyId,
        string normalizedDisplayName,
        CancellationToken ct = default);
    Task AddCustomerAsync(ProjectCustomer customer, CancellationToken ct = default);
    Task AddInteractionAsync(CustomerInteraction interaction, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
