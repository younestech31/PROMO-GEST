using PromoGest.Application.Services;
using PromoGest.Contracts.Auth;
using PromoGest.Contracts.Projects;
using PromoGest.Contracts.Users;
using PromoGest.Domain.Entities;
using PromoGest.Domain.Enums;
using PromoGest.Domain.Exceptions;
using PromoGest.Infrastructure.Security;
using PromoGest.Infrastructure.Storage;
using Xunit;

namespace PromoGest.Application.Tests;

public sealed partial class ApplicationSecurityAndFoundationTests
{
    private static (InMemoryStore Store, FakeClock Clock, ProjectDocumentService Documents, LocalFileStorageService Storage, RequestMetadata Meta, SetupService Setup, UserManagementService Users, ProjectService Projects)
        BuildDocumentLinkHarness(string tempRoot)
    {
        var store = new InMemoryStore();
        var clock = new FakeClock();
        var hasher = new Pbkdf2PasswordHasher();
        var storage = new LocalFileStorageService(new LocalStorageOptions { RootDirectory = tempRoot }, clock);
        var setup = new SetupService(store, hasher, store, clock);
        var users = new UserManagementService(store, store, hasher, store, clock);
        var projects = new ProjectService(store, store, store, clock);
        var documents = new ProjectDocumentService(store, store, store, storage, store, clock);
        return (store, clock, documents, storage, new RequestMetadata("127.0.0.1", "xUnit"), setup, users, projects);
    }

    private static async Task<ProjectDocumentDto> UploadTextAsync(
        ProjectDocumentService documents, Guid actorId, Guid projectId, RequestMetadata meta,
        string name, string category, bool isIdentity = false)
    {
        await using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes($"content-{name}"));
        return await documents.UploadAsync(actorId, projectId, ms, name, category, null, ms.Length, meta, isCustomerIdentitySensitive: isIdentity);
    }

    [Fact]
    public async Task DocumentLinks_ValidationDuplicationAndSupersede_EnforcedWithAudits()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"promogest-links-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            var (store, clock, docSvc, _, meta, setup, userSvc, projectSvc) = BuildDocumentLinkHarness(tempRoot);
            var init = await setup.InitializeAsync(ValidInitRequest(), meta);
            var project = await projectSvc.CreateProjectAsync(
                init.SystemAdminUserId,
                new CreateProjectRequest("PRJ-LINK-01", "روابط الوثائق", "Liens documents", "16", "Alger", "Hydra", null, null, null, null, "Planning", 0m, 1, 10),
                meta);

            var note = await UploadTextAsync(docSvc, init.SystemAdminUserId, project.Id, meta, "note.txt", "Other");

            var reservation = ProjectSalesReservation.Create(
                project.Id, Guid.NewGuid(), Guid.NewGuid(), "RES-LINK-0001",
                clock.UtcNow, clock.UtcNow.AddDays(7), init.SystemAdminUserId, clock.UtcNow);
            store.SalesReservations.Add(reservation);

            // A valid typed link is created and audited.
            var link = await docSvc.CreateLinkAsync(
                init.SystemAdminUserId, project.Id, note.Id,
                new CreateDocumentLinkRequest(DocumentLink.RoleHoldAttachment, reservation.Id, null, null, null, null, null),
                meta);
            Assert.Equal(DocumentLink.RoleHoldAttachment, link.LinkRole);
            Assert.Equal(reservation.Id, link.ReservationId);
            Assert.Equal("note.txt", link.StoredFileName);
            Assert.Equal("Active", link.StoredFileLifecycleState);
            Assert.Null(link.SupersededAtUtc);
            Assert.Contains(store.AuditLogs, entry =>
                entry.EventType == "DOCUMENT_LINK_CREATED" && entry.TargetEntityId == link.Id.ToString());

            // Duplicate active link is rejected.
            var duplicate = await Assert.ThrowsAsync<ConflictDomainException>(() => docSvc.CreateLinkAsync(
                init.SystemAdminUserId, project.Id, note.Id,
                new CreateDocumentLinkRequest(DocumentLink.RoleHoldAttachment, reservation.Id, null, null, null, null, null),
                meta));
            Assert.Equal("DOCUMENT_LINK_EXISTS", duplicate.Code);

            // Unknown role.
            var unknownRole = await Assert.ThrowsAsync<DomainException>(() => docSvc.CreateLinkAsync(
                init.SystemAdminUserId, project.Id, note.Id,
                new CreateDocumentLinkRequest("MADE_UP_ROLE", null, null, null, null, null, Guid.NewGuid()),
                meta));
            Assert.Equal("DOCUMENT_LINK_ROLE_UNKNOWN", unknownRole.Code);

            // Role and target must pair structurally.
            var mismatch = await Assert.ThrowsAsync<DomainException>(() => docSvc.CreateLinkAsync(
                init.SystemAdminUserId, project.Id, note.Id,
                new CreateDocumentLinkRequest(DocumentLink.RoleHoldAttachment, null, null, null, null, null, Guid.NewGuid()),
                meta));
            Assert.Equal("DOCUMENT_LINK_TARGET_INVALID", mismatch.Code);

            // Two targets at once.
            var twoTargets = await Assert.ThrowsAsync<DomainException>(() => docSvc.CreateLinkAsync(
                init.SystemAdminUserId, project.Id, note.Id,
                new CreateDocumentLinkRequest(DocumentLink.RoleHoldAttachment, reservation.Id, null, null, null, null, Guid.NewGuid()),
                meta));
            Assert.Equal("DOCUMENT_LINK_TARGET_INVALID", twoTargets.Code);

            // Module F/G/H targets are not shipped yet.
            var unsupported = await Assert.ThrowsAsync<DomainException>(() => docSvc.CreateLinkAsync(
                init.SystemAdminUserId, project.Id, note.Id,
                new CreateDocumentLinkRequest(DocumentLink.RoleContractAttachment, null, Guid.NewGuid(), null, null, null, null),
                meta));
            Assert.Equal("DOCUMENT_LINK_TARGET_UNSUPPORTED", unsupported.Code);

            // Cross-project reservation target is rejected.
            var foreignReservation = ProjectSalesReservation.Create(
                Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "RES-LINK-9999",
                clock.UtcNow, clock.UtcNow.AddDays(7), init.SystemAdminUserId, clock.UtcNow);
            store.SalesReservations.Add(foreignReservation);
            var crossProject = await Assert.ThrowsAsync<DomainException>(() => docSvc.CreateLinkAsync(
                init.SystemAdminUserId, project.Id, note.Id,
                new CreateDocumentLinkRequest(DocumentLink.RoleHoldAttachment, foreignReservation.Id, null, null, null, null, null),
                meta));
            Assert.Equal("DOCUMENT_LINK_TARGET_PROJECT_MISMATCH", crossProject.Code);

            // Supersede requires a reason, then retires the link and blocks double-supersede.
            var missingReason = await Assert.ThrowsAsync<DomainException>(() => docSvc.SupersedeLinkAsync(
                init.SystemAdminUserId, project.Id, note.Id, link.Id, new SupersedeDocumentLinkRequest("  "), meta));
            Assert.Equal("DOCUMENT_LINK_SUPERSEDE_REASON_REQUIRED", missingReason.Code);

            var superseded = await docSvc.SupersedeLinkAsync(
                init.SystemAdminUserId, project.Id, note.Id, link.Id,
                new SupersedeDocumentLinkRequest("Reservation renumbered"), meta);
            Assert.NotNull(superseded.SupersededAtUtc);
            Assert.Equal("Reservation renumbered", superseded.SupersedeReason);
            Assert.Contains(store.AuditLogs, entry =>
                entry.EventType == "DOCUMENT_LINK_SUPERSEDED" && entry.TargetEntityId == link.Id.ToString());

            var twiceSuperseded = await Assert.ThrowsAsync<ConflictDomainException>(() => docSvc.SupersedeLinkAsync(
                init.SystemAdminUserId, project.Id, note.Id, link.Id, new SupersedeDocumentLinkRequest("again"), meta));
            Assert.Equal("DOCUMENT_LINK_ALREADY_SUPERSEDED", twiceSuperseded.Code);

            // A superseded (file, role, target) triple may be linked again.
            var relinked = await docSvc.CreateLinkAsync(
                init.SystemAdminUserId, project.Id, note.Id,
                new CreateDocumentLinkRequest(DocumentLink.RoleHoldAttachment, reservation.Id, null, null, null, null, null),
                meta);
            Assert.NotEqual(link.Id, relinked.Id);
            Assert.Null(relinked.SupersededAtUtc);

            // Listings show only active links unless superseded history is requested.
            var activeOnly = await docSvc.ListLinksAsync(init.SystemAdminUserId, project.Id, note.Id, includeSuperseded: false, meta);
            var single = Assert.Single(activeOnly);
            Assert.Equal(relinked.Id, single.Id);
            var withHistory = await docSvc.ListLinksAsync(init.SystemAdminUserId, project.Id, note.Id, includeSuperseded: true, meta);
            Assert.Equal(2, withHistory.Count);

            // P2-02 §4 lifecycle rule: archiving the file keeps its links as visible history.
            var archived = await docSvc.ArchiveAsync(
                init.SystemAdminUserId, project.Id, note.Id,
                new ArchiveProjectDocumentRequest("Retention schedule", note.ConcurrencyStamp), meta);
            Assert.Equal("Archived", archived.LifecycleState);
            var archivedLinks = await docSvc.ListLinksAsync(init.SystemAdminUserId, project.Id, note.Id, includeSuperseded: true, meta);
            Assert.Equal(2, archivedLinks.Count);
            Assert.All(archivedLinks, l => Assert.Equal("Archived", l.StoredFileLifecycleState));
        }
        finally { if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, recursive: true); }
    }

    [Fact]
    public async Task DocumentLinks_PartyKycAndIdentityGates_EnforcedOnEveryPath()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"promogest-links-kyc-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            var (store, clock, docSvc, _, meta, setup, userSvc, projectSvc) = BuildDocumentLinkHarness(tempRoot);
            var init = await setup.InitializeAsync(ValidInitRequest(), meta);
            var project = await projectSvc.CreateProjectAsync(
                init.SystemAdminUserId,
                new CreateProjectRequest("PRJ-LINK-KYC", "روابط الهوية", "Liens identité", "16", "Alger", "Hydra", null, null, null, null, "Planning", 0m, 1, 10),
                meta);

            var siteUser = await userSvc.CreateEmployeeAsync(
                init.SystemAdminUserId,
                new CreateEmployeeRequest("site.link", "Site Link", "site.link@elbahdja.dz", null, "StrongPass123", "fr", new[] { Role.SiteEngineerCode }),
                meta);
            var commUser = await userSvc.CreateEmployeeAsync(
                init.SystemAdminUserId,
                new CreateEmployeeRequest("comm.link", "Commercial Link", "comm.link@elbahdja.dz", null, "StrongPass123", "fr", new[] { Role.CommercialManagerCode }),
                meta);
            await projectSvc.AssignMemberAsync(init.SystemAdminUserId, project.Id,
                new AssignProjectMemberRequest(siteUser.Id, nameof(ProjectRole.SiteSupervisor), false, false, true, true), meta);
            await projectSvc.AssignMemberAsync(init.SystemAdminUserId, project.Id,
                new AssignProjectMemberRequest(commUser.Id, nameof(ProjectRole.CommercialAgent), false, true, false, true), meta);

            var note = await UploadTextAsync(docSvc, init.SystemAdminUserId, project.Id, meta, "note.txt", "Other");
            // Identity-sensitive document filed under a neutral category ("disguised").
            var disguisedIdDoc = await UploadTextAsync(docSvc, init.SystemAdminUserId, project.Id, meta, "passport.txt", "Other", isIdentity: true);
            var party = Party.Create(Guid.NewGuid(), PartyKind.Person, "Karima Client", clock.UtcNow);
            var customer = ProjectCustomer.Create(
                project.Id, party.Id, null, "0550445566", null, null, "fr",
                CustomerSource.WalkIn, disguisedIdDoc.Id, commUser.Id, clock.UtcNow);
            customer.AttachParty(party);
            store.Parties.Add(party);
            store.ProjectCustomers.Add(customer);

            // SiteEngineer lacks customers.read and cannot create Party KYC links.
            var deniedKycCreate = await Assert.ThrowsAsync<ForbiddenDomainException>(() => docSvc.CreateLinkAsync(
                siteUser.Id, project.Id, disguisedIdDoc.Id,
                new CreateDocumentLinkRequest(DocumentLink.RolePartyKyc, null, null, null, null, null, party.Id),
                meta));
            Assert.Equal("DOCUMENT_LINK_CREATE_DENIED", deniedKycCreate.Code);
            Assert.Contains(store.AuditLogs, entry =>
                entry.EventType == "DOCUMENT_LINK_CREATE_DENIED" && entry.ActorUserId == siteUser.Id);

            // CommercialManager has customers.read and may create Party KYC links.
            var kycLink = await docSvc.CreateLinkAsync(
                commUser.Id, project.Id, disguisedIdDoc.Id,
                new CreateDocumentLinkRequest(DocumentLink.RolePartyKyc, null, null, null, null, null, party.Id),
                meta);
            Assert.Equal(party.Id, kycLink.PartyId);

            // SiteEngineer may link an ordinary document (category gate passes)...
            var reservation = ProjectSalesReservation.Create(
                project.Id, Guid.NewGuid(), Guid.NewGuid(), "RES-LINK-0002",
                clock.UtcNow, clock.UtcNow.AddDays(7), init.SystemAdminUserId, clock.UtcNow);
            store.SalesReservations.Add(reservation);
            var siteLink = await docSvc.CreateLinkAsync(
                siteUser.Id, project.Id, note.Id,
                new CreateDocumentLinkRequest(DocumentLink.RoleHoldAttachment, reservation.Id, null, null, null, null, null),
                meta);
            Assert.NotEqual(Guid.Empty, siteLink.Id);
            Assert.Equal(note.Id, siteLink.StoredFileId);

            // ...but the identity document's links stay hidden from SiteEngineer (sensitivity
            // gate), with an audited refusal that leaks no metadata.
            var identityListDenied = await Assert.ThrowsAsync<ForbiddenDomainException>(() =>
                docSvc.ListLinksAsync(siteUser.Id, project.Id, disguisedIdDoc.Id, includeSuperseded: false, meta));
            Assert.Equal("DOCUMENT_LINK_ACCESS_DENIED", identityListDenied.Code);
            Assert.Contains(store.AuditLogs, entry =>
                entry.EventType == "DOCUMENT_LINK_ACCESS_DENIED" &&
                entry.ActorUserId == siteUser.Id &&
                entry.TargetEntityId == disguisedIdDoc.Id.ToString());

            // The same actor lists links of the ordinary document without trouble.
            var visibleList = await docSvc.ListLinksAsync(siteUser.Id, project.Id, note.Id, includeSuperseded: false, meta);
            Assert.Single(visibleList);

            // Reverse lookup resolves both targets for the admin; SiteEngineer sees only the
            // non-sensitive link and the hidden one is audited.
            var adminByParty = await docSvc.ListLinksByTargetAsync(
                init.SystemAdminUserId, project.Id, "party", party.Id, includeSuperseded: false, meta);
            Assert.Single(adminByParty);
            var adminByReservation = await docSvc.ListLinksByTargetAsync(
                init.SystemAdminUserId, project.Id, "reservation", reservation.Id, includeSuperseded: false, meta);
            Assert.Single(adminByReservation);

            var siteByReservation = await docSvc.ListLinksByTargetAsync(
                siteUser.Id, project.Id, "reservation", reservation.Id, includeSuperseded: false, meta);
            Assert.Single(siteByReservation);

            // A project-wide reverse lookup hides the KYC link from SiteEngineer and audits it.
            var before = store.AuditLogs.Count(entry => entry.EventType == "DOCUMENT_LINK_ACCESS_DENIED");
            var siteAll = await docSvc.ListLinksByTargetAsync(
                siteUser.Id, project.Id, null, null, includeSuperseded: false, meta);
            Assert.Single(siteAll);
            Assert.Equal(before + 1, store.AuditLogs.Count(entry => entry.EventType == "DOCUMENT_LINK_ACCESS_DENIED"));

            // Unknown reverse-lookup target type is rejected.
            var unknownTarget = await Assert.ThrowsAsync<DomainException>(() => docSvc.ListLinksByTargetAsync(
                init.SystemAdminUserId, project.Id, "wallet", Guid.NewGuid(), includeSuperseded: false, meta));
            Assert.Equal("DOCUMENT_LINK_TARGET_INVALID", unknownTarget.Code);
        }
        finally { if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, recursive: true); }
    }

    [Fact]
    public async Task DocumentLinks_SupersedeScoping_RefusesForeignFileAndForeignProject()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"promogest-links-scope-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            var (store, clock, docSvc, _, meta, setup, userSvc, projectSvc) = BuildDocumentLinkHarness(tempRoot);
            var init = await setup.InitializeAsync(ValidInitRequest(), meta);
            var project = await projectSvc.CreateProjectAsync(
                init.SystemAdminUserId,
                new CreateProjectRequest("PRJ-LINK-SCOPE", "نطاق الروابط", "Portée des liens", "16", "Alger", "Hydra", null, null, null, null, "Planning", 0m, 1, 10),
                meta);
            var otherProject = await projectSvc.CreateProjectAsync(
                init.SystemAdminUserId,
                new CreateProjectRequest("PRJ-LINK-OTHER", "مشروع آخر", "Autre projet", "16", "Alger", "Hydra", null, null, null, null, "Planning", 0m, 1, 10),
                meta);

            var noteA = await UploadTextAsync(docSvc, init.SystemAdminUserId, project.Id, meta, "a.txt", "Other");
            var noteB = await UploadTextAsync(docSvc, init.SystemAdminUserId, project.Id, meta, "b.txt", "Other");
            var reservation = ProjectSalesReservation.Create(
                project.Id, Guid.NewGuid(), Guid.NewGuid(), "RES-LINK-0003",
                clock.UtcNow, clock.UtcNow.AddDays(7), init.SystemAdminUserId, clock.UtcNow);
            store.SalesReservations.Add(reservation);

            var linkOnA = await docSvc.CreateLinkAsync(
                init.SystemAdminUserId, project.Id, noteA.Id,
                new CreateDocumentLinkRequest(DocumentLink.RoleHoldAttachment, reservation.Id, null, null, null, null, null),
                meta);

            // A link id belonging to another file is not supersedeable through this file.
            var foreignFile = await Assert.ThrowsAsync<NotFoundDomainException>(() => docSvc.SupersedeLinkAsync(
                init.SystemAdminUserId, project.Id, noteB.Id, linkOnA.Id, new SupersedeDocumentLinkRequest("wrong file"), meta));
            Assert.Equal("DOCUMENT_LINK_NOT_FOUND", foreignFile.Code);

            // Link endpoints are project-scoped: another project's file is never resolved.
            var foreignProjectFile = await Assert.ThrowsAsync<NotFoundDomainException>(() => docSvc.ListLinksAsync(
                init.SystemAdminUserId, otherProject.Id, noteA.Id, includeSuperseded: false, meta));
            Assert.Equal("PROJECT_DOCUMENT_NOT_FOUND", foreignProjectFile.Code);
        }
        finally { if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, recursive: true); }
    }
}
