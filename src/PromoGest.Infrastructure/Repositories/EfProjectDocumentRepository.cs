using Microsoft.EntityFrameworkCore;
using PromoGest.Application.Interfaces;
using PromoGest.Domain.Entities;
using PromoGest.Domain.Enums;
using PromoGest.Infrastructure.Persistence;

namespace PromoGest.Infrastructure.Repositories;

public sealed class EfProjectDocumentRepository : IProjectDocumentRepository
{
    private readonly AppDbContext _dbContext;

    public EfProjectDocumentRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ProjectDocumentListItem>> ListProjectDocumentsAsync(
        Guid projectId,
        bool includeArchived,
        CancellationToken ct = default)
    {
        return await (
            from file in _dbContext.StoredFiles.AsNoTracking()
            join user in _dbContext.Users.AsNoTracking()
                on file.UploadedByUserId equals user.Id
            where file.Scope == StoredFileScope.Project && file.ProjectId == projectId &&
                  (includeArchived || file.LifecycleState == StoredFileLifecycleState.Active)
            orderby file.CreatedAtUtc descending, file.Id
            select new ProjectDocumentListItem(file, user.FullName)
        ).ToListAsync(ct);
    }

    public Task<StoredFile?> GetProjectDocumentAsync(
        Guid projectId,
        Guid fileId,
        CancellationToken ct = default)
        => _dbContext.StoredFiles.FirstOrDefaultAsync(
            file => file.Id == fileId &&
                    file.ProjectId == projectId &&
                    file.Scope == StoredFileScope.Project,
            ct);

    public async Task<IReadOnlySet<Guid>> ListCustomerIdentityDocumentIdsAsync(
        Guid projectId,
        CancellationToken ct = default)
    {
        var ids = await _dbContext.ProjectCustomers
            .AsNoTracking()
            .Where(customer =>
                customer.ProjectId == projectId &&
                customer.IdentityDocumentStoredFileId != null)
            .Select(customer => customer.IdentityDocumentStoredFileId!.Value)
            .Distinct()
            .ToListAsync(ct);

        return ids.ToHashSet();
    }

    public Task<bool> IsCustomerIdentityDocumentAsync(
        Guid projectId,
        Guid fileId,
        CancellationToken ct = default)
        => _dbContext.ProjectCustomers
            .AsNoTracking()
            .AnyAsync(
                customer =>
                    customer.ProjectId == projectId &&
                    customer.IdentityDocumentStoredFileId == fileId,
                ct);

    public Task AddAsync(StoredFile file, CancellationToken ct = default)
    {
        _dbContext.StoredFiles.Add(file);
        return Task.CompletedTask;
    }

    // ===== P2-02 typed document links =====

    public Task AddLinkAsync(DocumentLink link, CancellationToken ct = default)
    {
        _dbContext.DocumentLinks.Add(link);
        return Task.CompletedTask;
    }

    public Task<DocumentLink?> GetLinkAsync(Guid projectId, Guid linkId, CancellationToken ct = default)
        => _dbContext.DocumentLinks.FirstOrDefaultAsync(
            link => link.Id == linkId && link.ProjectId == projectId,
            ct);

    public async Task<IReadOnlyList<DocumentLink>> ListLinksAsync(
        Guid projectId,
        Guid fileId,
        bool includeSuperseded,
        CancellationToken ct = default)
        => await _dbContext.DocumentLinks
            .AsNoTracking()
            .Where(link =>
                link.ProjectId == projectId &&
                link.StoredFileId == fileId &&
                (includeSuperseded || link.SupersededAtUtc == null))
            .OrderBy(link => link.CreatedAtUtc)
            .ThenBy(link => link.Id)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<DocumentLink>> ListLinksByTargetAsync(
        Guid projectId,
        bool includeSuperseded,
        string? targetType,
        Guid? targetId,
        CancellationToken ct = default)
    {
        var query = _dbContext.DocumentLinks
            .AsNoTracking()
            .Where(link => link.ProjectId == projectId &&
                           (includeSuperseded || link.SupersededAtUtc == null));

        if (targetType is not null && targetId is not null)
        {
            var id = targetId.Value;
            query = targetType switch
            {
                "reservation" => query.Where(link => link.ReservationId == id),
                "salesContract" => query.Where(link => link.SalesContractId == id),
                "contractVersion" => query.Where(link => link.ContractVersionId == id),
                "milestoneEvidence" => query.Where(link => link.MilestoneEvidenceId == id),
                "paymentReceipt" => query.Where(link => link.PaymentReceiptId == id),
                "party" => query.Where(link => link.PartyId == id),
                _ => throw new Domain.Exceptions.DomainException(
                    "DOCUMENT_LINK_TARGET_INVALID",
                    "Unknown link target type.")
            };
        }

        return await query
            .OrderBy(link => link.CreatedAtUtc)
            .ThenBy(link => link.Id)
            .ToListAsync(ct);
    }

    public Task<DocumentLink?> FindActiveLinkAsync(
        Guid fileId,
        string linkRole,
        Guid? reservationId,
        Guid? salesContractId,
        Guid? contractVersionId,
        Guid? milestoneEvidenceId,
        Guid? paymentReceiptId,
        Guid? partyId,
        CancellationToken ct = default)
        => _dbContext.DocumentLinks.FirstOrDefaultAsync(
            link =>
                link.StoredFileId == fileId &&
                link.LinkRole == linkRole &&
                link.SupersededAtUtc == null &&
                link.ReservationId == reservationId &&
                link.SalesContractId == salesContractId &&
                link.ContractVersionId == contractVersionId &&
                link.MilestoneEvidenceId == milestoneEvidenceId &&
                link.PaymentReceiptId == paymentReceiptId &&
                link.PartyId == partyId,
            ct);

    public Task<bool> ReservationBelongsToProjectAsync(
        Guid reservationId,
        Guid projectId,
        CancellationToken ct = default)
        => _dbContext.ProjectSalesReservations
            .AsNoTracking()
            .AnyAsync(reservation => reservation.Id == reservationId && reservation.ProjectId == projectId, ct);

    public Task SaveChangesAsync(CancellationToken ct = default)
        => _dbContext.SaveChangesAsync(ct);
}
