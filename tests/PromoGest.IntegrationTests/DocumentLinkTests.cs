using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using PromoGest.Contracts.Auth;
using PromoGest.Contracts.Common;
using PromoGest.Contracts.Projects;
using PromoGest.Contracts.Users;
using PromoGest.Domain.Entities;
using PromoGest.Domain.Enums;
using PromoGest.Infrastructure.Persistence;
using Xunit;

namespace PromoGest.IntegrationTests;

public sealed partial class PostgresEndToEndTests
{

    private static async Task AssertDocumentLinksRollbackFailureAsync(Func<Task> operation)
    {
        var exception = await Record.ExceptionAsync(operation);
        var current = exception;
        Npgsql.PostgresException? postgresException = null;
        while (current is not null)
        {
            if (current is Npgsql.PostgresException match)
            {
                postgresException = match;
                break;
            }
            current = current.InnerException;
        }

        Assert.True(
            postgresException is not null,
            $"Expected PostgreSQL 55000 containing 'Cannot roll back DocumentLinks', but got '{exception?.GetType().FullName ?? "no exception"}'.");
        Assert.Equal("55000", postgresException!.SqlState);
        Assert.Contains("Cannot roll back DocumentLinks", postgresException.Message);
    }

    private const string PreviousDocumentLinkMigrationId = "20261211180000_StoredFileMetadataLifecycle";

    [Fact]
    public async Task DocumentLinksMigration_TypedTargetChecks_EnforcedOnPostgreSql18()
    {
        var runtime = await _fixture.CreateIsolatedDatabaseConnectionStringAsync(PreviousDocumentLinkMigrationId);
        var owner = _fixture.GetMigrationConnectionString(runtime);
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(runtime).Options;
        var ownerOptions = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(owner).Options;
        var now = DateTimeOffset.UtcNow;
        Guid userId;
        Guid projectId;
        Guid fileId;
        Guid partyId;
        Guid activeLinkId;

        // Up: the document_links table lands with its typed CHECKs and partial unique index.
        await using (var db = new AppDbContext(ownerOptions))
        {
            Assert.False(db.Database.HasPendingModelChanges());
            await db.Database.MigrateAsync();
        }

        await using (var db = new AppDbContext(options))
        {
            var user = User.CreateEmployee("links.mig", "Links Migration", "links.mig@example.dz", null, "test-hash", "fr", now);
            db.Users.Add(user);
            var project = Project.Create("LINKS-MIG", "مشروع", "Projet", "16", "Alger", "Hydra", null, null, null, null,
                ProjectStatus.Planning, 0m, 0, 0, user.Id, now);
            db.Projects.Add(project);
            var file = StoredFile.Create(
                "link-doc.txt", "links/link-doc.txt", "text/plain", 1,
                new string('c', 64), "Other", null, StoredFileScope.Project, project.Id, user.Id, now);
            db.StoredFiles.Add(file);
            var party = Party.Create(Guid.NewGuid(), PartyKind.Person, "Client Lien", now);
            db.Parties.Add(party);
            await db.SaveChangesAsync();
            userId = user.Id;
            projectId = project.Id;
            fileId = file.Id;
            partyId = party.Id;

            var link = DocumentLink.Create(
                Guid.NewGuid(), fileId, projectId, DocumentLink.RolePartyKyc,
                null, null, null, null, null, partyId, userId, now);
            db.DocumentLinks.Add(link);
            await db.SaveChangesAsync();
            activeLinkId = link.Id;
        }

        // Typed CHECKs reject impossible rows at the database level.
        await using (var connection = new Npgsql.NpgsqlConnection(runtime))
        {
            await connection.OpenAsync();

            // Two targets at once violate ck_document_links_single_target.
            await using (var command = new Npgsql.NpgsqlCommand("""
                INSERT INTO document_links (id, stored_file_id, project_id, link_role,
                    reservation_id, sales_contract_id, contract_version_id, milestone_evidence_id,
                    payment_receipt_id, party_id, created_by_user_id, created_at_utc, updated_at_utc, concurrency_stamp)
                VALUES (@id, @file, @project, 'PARTY_KYC',
                    NULL, gen_random_uuid(), NULL, NULL, NULL, @party, @user, @now, @now, @stamp);
                """, connection))
            {
                command.Parameters.AddWithValue("id", Guid.NewGuid());
                command.Parameters.AddWithValue("file", fileId);
                command.Parameters.AddWithValue("project", projectId);
                command.Parameters.AddWithValue("party", partyId);
                command.Parameters.AddWithValue("user", userId);
                command.Parameters.AddWithValue("now", now);
                command.Parameters.AddWithValue("stamp", Guid.NewGuid());
                await Assert.ThrowsAsync<Npgsql.PostgresException>(() => command.ExecuteNonQueryAsync());
            }

            // Role/target mismatch violates ck_document_links_role_target.
            await using (var command = new Npgsql.NpgsqlCommand("""
                INSERT INTO document_links (id, stored_file_id, project_id, link_role,
                    reservation_id, sales_contract_id, contract_version_id, milestone_evidence_id,
                    payment_receipt_id, party_id, created_by_user_id, created_at_utc, updated_at_utc, concurrency_stamp)
                VALUES (@id, @file, @project, 'HOLD_ATTACHMENT',
                    NULL, NULL, NULL, NULL, NULL, @party, @user, @now, @now, @stamp);
                """, connection))
            {
                command.Parameters.AddWithValue("id", Guid.NewGuid());
                command.Parameters.AddWithValue("file", fileId);
                command.Parameters.AddWithValue("project", projectId);
                command.Parameters.AddWithValue("party", partyId);
                command.Parameters.AddWithValue("user", userId);
                command.Parameters.AddWithValue("now", now);
                command.Parameters.AddWithValue("stamp", Guid.NewGuid());
                await Assert.ThrowsAsync<Npgsql.PostgresException>(() => command.ExecuteNonQueryAsync());
            }

            // A duplicate active (file, role, target) violates the target-scoped partial unique index.
            await using (var command = new Npgsql.NpgsqlCommand("""
                INSERT INTO document_links (id, stored_file_id, project_id, link_role,
                    reservation_id, sales_contract_id, contract_version_id, milestone_evidence_id,
                    payment_receipt_id, party_id, created_by_user_id, created_at_utc, updated_at_utc, concurrency_stamp)
                VALUES (@id, @file, @project, 'PARTY_KYC',
                    NULL, NULL, NULL, NULL, NULL, @party, @user, @now, @now, @stamp);
                """, connection))
            {
                command.Parameters.AddWithValue("id", Guid.NewGuid());
                command.Parameters.AddWithValue("file", fileId);
                command.Parameters.AddWithValue("project", projectId);
                command.Parameters.AddWithValue("party", partyId);
                command.Parameters.AddWithValue("user", userId);
                command.Parameters.AddWithValue("now", now);
                command.Parameters.AddWithValue("stamp", Guid.NewGuid());
                await Assert.ThrowsAsync<Npgsql.PostgresException>(() => command.ExecuteNonQueryAsync());
            }

            // Orphan targets are impossible: an unknown party violates the active FK.
            await using (var command = new Npgsql.NpgsqlCommand("""
                INSERT INTO document_links (id, stored_file_id, project_id, link_role,
                    reservation_id, sales_contract_id, contract_version_id, milestone_evidence_id,
                    payment_receipt_id, party_id, created_by_user_id, created_at_utc, updated_at_utc, concurrency_stamp)
                VALUES (@id, @file, @project, 'PARTY_KYC',
                    NULL, NULL, NULL, NULL, NULL, @party, @user, @now, @now, @stamp);
                """, connection))
            {
                command.Parameters.AddWithValue("id", Guid.NewGuid());
                command.Parameters.AddWithValue("file", fileId);
                command.Parameters.AddWithValue("project", projectId);
                command.Parameters.AddWithValue("party", Guid.NewGuid());
                command.Parameters.AddWithValue("user", userId);
                command.Parameters.AddWithValue("now", now);
                command.Parameters.AddWithValue("stamp", Guid.NewGuid());
                await Assert.ThrowsAsync<Npgsql.PostgresException>(() => command.ExecuteNonQueryAsync());
            }

            // Superseded rows stay as history and the same (file, role, target) may link again.
            await using (var command = new Npgsql.NpgsqlCommand("""
                UPDATE document_links
                SET superseded_at_utc = @now, superseded_by_user_id = @user, supersede_reason = 'relinked'
                WHERE id = @id;
                """, connection))
            {
                command.Parameters.AddWithValue("id", activeLinkId);
                command.Parameters.AddWithValue("user", userId);
                command.Parameters.AddWithValue("now", now);
                Assert.Equal(1, await command.ExecuteNonQueryAsync());
            }

            await using (var command = new Npgsql.NpgsqlCommand("""
                INSERT INTO document_links (id, stored_file_id, project_id, link_role,
                    reservation_id, sales_contract_id, contract_version_id, milestone_evidence_id,
                    payment_receipt_id, party_id, created_by_user_id, created_at_utc, updated_at_utc, concurrency_stamp)
                VALUES (@id, @file, @project, 'PARTY_KYC',
                    NULL, NULL, NULL, NULL, NULL, @party, @user, @now, @now, @stamp);
                """, connection))
            {
                command.Parameters.AddWithValue("id", Guid.NewGuid());
                command.Parameters.AddWithValue("file", fileId);
                command.Parameters.AddWithValue("project", projectId);
                command.Parameters.AddWithValue("party", partyId);
                command.Parameters.AddWithValue("user", userId);
                command.Parameters.AddWithValue("now", now);
                command.Parameters.AddWithValue("stamp", Guid.NewGuid());
                Assert.Equal(1, await command.ExecuteNonQueryAsync());
            }

            // Planned Module F/G/H targets stay writable as plain typed columns (no FK yet).
            await using (var command = new Npgsql.NpgsqlCommand("""
                INSERT INTO document_links (id, stored_file_id, project_id, link_role,
                    reservation_id, sales_contract_id, contract_version_id, milestone_evidence_id,
                    payment_receipt_id, party_id, created_by_user_id, created_at_utc, updated_at_utc, concurrency_stamp)
                VALUES (@id, @file, @project, 'CONTRACT_ATTACHMENT',
                    NULL, gen_random_uuid(), NULL, NULL, NULL, NULL, @user, @now, @now, @stamp);
                """, connection))
            {
                command.Parameters.AddWithValue("id", Guid.NewGuid());
                command.Parameters.AddWithValue("file", fileId);
                command.Parameters.AddWithValue("project", projectId);
                command.Parameters.AddWithValue("user", userId);
                command.Parameters.AddWithValue("now", now);
                command.Parameters.AddWithValue("stamp", Guid.NewGuid());
                Assert.Equal(1, await command.ExecuteNonQueryAsync());
            }
        }

        // Down is fail-closed while any active or superseded link exists.
        // Otherwise dropping the table would destroy target associations and link history.
        await using (var db = new AppDbContext(ownerOptions))
        {
            var migrator = db.GetService<IMigrator>();
            await AssertDocumentLinksRollbackFailureAsync(
                () => migrator.MigrateAsync(PreviousDocumentLinkMigrationId));

            var preservedLinks = await db.DocumentLinks.AsNoTracking().ToListAsync();
            Assert.Equal(3, preservedLinks.Count);
            Assert.Contains(preservedLinks, link => link.Id == activeLinkId && link.SupersededAtUtc is not null);
            Assert.Contains(preservedLinks, link => link.SupersededAtUtc is null && link.PartyId == partyId);
            Assert.Contains(preservedLinks, link => link.LinkRole == "CONTRACT_ATTACHMENT");

            // In this isolated migration fixture only, empty the synthetic rows to prove
            // the rollback remains available when no DocumentLink data would be lost.
            await db.Database.ExecuteSqlRawAsync("DELETE FROM document_links");
            await migrator.MigrateAsync(PreviousDocumentLinkMigrationId);
            var files = await db.StoredFiles.AsNoTracking().ToListAsync();
            Assert.Single(files);
            await Assert.ThrowsAsync<Npgsql.PostgresException>(() =>
                db.Database.ExecuteSqlRawAsync("SELECT 1 FROM document_links LIMIT 1"));
        }

        // Up again: the schema is stable and remains writable.
        await using (var db = new AppDbContext(ownerOptions))
        {
            await db.Database.MigrateAsync();
            Assert.False(db.Database.HasPendingModelChanges());
            var links = await db.DocumentLinks.AsNoTracking().ToListAsync();
            Assert.Empty(links);
            var link = DocumentLink.Create(
                Guid.NewGuid(), fileId, projectId, DocumentLink.RolePartyKyc,
                null, null, null, null, null, partyId, userId, now);
            db.DocumentLinks.Add(link);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task DocumentLinks_CreateListReverseSupersede_GatesAndIsolation_EndToEnd()
    {
        var connStr = await _fixture.CreateIsolatedDatabaseConnectionStringAsync();
        var tempRoot = Path.Combine(Path.GetTempPath(), $"promogest_links_http_{Guid.NewGuid():N}");

        await using var factory = CreateFactory(connStr, tempRoot);
        using var adminClient = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        await AttachCsrfTokenAsync(adminClient);
        Assert.Equal(HttpStatusCode.Created, (await adminClient.PostAsJsonAsync("/api/setup/initialize", ValidInitRequest())).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await adminClient.PostAsJsonAsync("/api/auth/login", new LoginRequest("sysadmin", "AtlasAdmin#2026"))).StatusCode);
        await AttachCsrfTokenAsync(adminClient);

        var projectResp = await adminClient.PostAsJsonAsync("/api/projects", new CreateProjectRequest(
            "PRJ-LINKS-01", "روابط الوثائق", "Liens documentaires", "16", "Alger", "Hydra",
            null, null, null, null, "Planning", 0m, 1, 10));
        Assert.Equal(HttpStatusCode.Created, projectResp.StatusCode);
        var project = await projectResp.Content.ReadFromJsonAsync<ProjectDto>();

        var siteResp = await adminClient.PostAsJsonAsync("/api/users", new CreateEmployeeRequest(
            "site.links", "Site Links", "site.links@atlasimmo.dz", null, "SitePass#2026", "fr", new[] { Role.SiteEngineerCode }));
        Assert.Equal(HttpStatusCode.Created, siteResp.StatusCode);
        var siteUser = await siteResp.Content.ReadFromJsonAsync<UserDto>();
        Assert.Equal(HttpStatusCode.OK, (await adminClient.PutAsJsonAsync(
            $"/api/projects/{project!.Id}/members",
            new AssignProjectMemberRequest(siteUser!.Id, "SiteSupervisor", false, false, true, true))).StatusCode);

        var commResp = await adminClient.PostAsJsonAsync("/api/users", new CreateEmployeeRequest(
            "comm.links", "Commercial Links", "comm.links@atlasimmo.dz", null, "CommPass#2026", "fr", new[] { Role.CommercialManagerCode }));
        Assert.Equal(HttpStatusCode.Created, commResp.StatusCode);
        var commUser = await commResp.Content.ReadFromJsonAsync<UserDto>();
        Assert.Equal(HttpStatusCode.OK, (await adminClient.PutAsJsonAsync(
            $"/api/projects/{project.Id}/members",
            new AssignProjectMemberRequest(commUser!.Id, "CommercialAgent", false, true, false, true))).StatusCode);

        // One ordinary document and one identity-sensitive document filed under "Other".
        async Task<ProjectDocumentDto> UploadAsync(string name, bool isIdentity)
        {
            using var form = new MultipartFormDataContent();
            form.Add(new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes($"content-{name}")), "file", name);
            form.Add(new StringContent("Other"), "category");
            form.Add(new StringContent(isIdentity ? "true" : "false"), "isCustomerIdentitySensitive");
            var upload = await adminClient.PostAsync($"/api/projects/{project.Id}/documents", form);
            Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
            return (await upload.Content.ReadFromJsonAsync<ProjectDocumentDto>())!;
        }

        var note = await UploadAsync("note.txt", false);
        var passport = await UploadAsync("passport.txt", true);

        Guid partyId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var party = Party.Create(Guid.NewGuid(), PartyKind.Person, "Client Liens", DateTimeOffset.UtcNow);
            var customer = ProjectCustomer.Create(
                project.Id, party.Id, null, "0550998877", null, null, "fr",
                CustomerSource.WalkIn, passport.Id, commUser.Id, DateTimeOffset.UtcNow);
            customer.AttachParty(party);
            db.Parties.Add(party);
            db.ProjectCustomers.Add(customer);
            await db.SaveChangesAsync();
            partyId = party.Id;
        }

        // Create: valid Party KYC link.
        var create = await adminClient.PostAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{passport.Id}/links",
            new CreateDocumentLinkRequest("PARTY_KYC", null, null, null, null, null, partyId));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var link = await create.Content.ReadFromJsonAsync<DocumentLinkDto>();
        Assert.Equal("PARTY_KYC", link!.LinkRole);
        Assert.Equal(partyId, link.PartyId);
        Assert.Equal("passport.txt", link.StoredFileName);
        Assert.Equal("Active", link.StoredFileLifecycleState);

        // Duplicate active link.
        var duplicate = await adminClient.PostAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{passport.Id}/links",
            new CreateDocumentLinkRequest("PARTY_KYC", null, null, null, null, null, partyId));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("DOCUMENT_LINK_EXISTS", (await duplicate.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);

        // List: only the active link, no superseded rows.
        var list = await adminClient.GetAsync($"/api/projects/{project.Id}/documents/{passport.Id}/links");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var links = await list.Content.ReadFromJsonAsync<List<DocumentLinkDto>>();
        Assert.Single(links!);

        // Supersede: reason required, then success, then double-supersede conflict.
        var noReason = await adminClient.PostAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{passport.Id}/links/{link.Id}/supersede",
            new SupersedeDocumentLinkRequest(null));
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);
        Assert.Equal("DOCUMENT_LINK_SUPERSEDE_REASON_REQUIRED", (await noReason.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);

        var supersede = await adminClient.PostAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{passport.Id}/links/{link.Id}/supersede",
            new SupersedeDocumentLinkRequest("Client renumbered"));
        Assert.Equal(HttpStatusCode.OK, supersede.StatusCode);
        var superseded = await supersede.Content.ReadFromJsonAsync<DocumentLinkDto>();
        Assert.NotNull(superseded!.SupersededAtUtc);
        Assert.Equal("Client renumbered", superseded.SupersedeReason);

        var twice = await adminClient.PostAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{passport.Id}/links/{link.Id}/supersede",
            new SupersedeDocumentLinkRequest("again"));
        Assert.Equal(HttpStatusCode.Conflict, twice.StatusCode);
        Assert.Equal("DOCUMENT_LINK_ALREADY_SUPERSEDED", (await twice.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);

        // Relink after supersede succeeds and both rows are visible with history.
        var relink = await adminClient.PostAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{passport.Id}/links",
            new CreateDocumentLinkRequest("PARTY_KYC", null, null, null, null, null, partyId));
        Assert.Equal(HttpStatusCode.Created, relink.StatusCode);
        var withHistory = await adminClient.GetAsync(
            $"/api/projects/{project.Id}/documents/{passport.Id}/links?includeSuperseded=true");
        Assert.Equal(HttpStatusCode.OK, withHistory.StatusCode);
        Assert.Equal(2, (await withHistory.Content.ReadFromJsonAsync<List<DocumentLinkDto>>())!.Count);

        // Reverse lookup by target.
        var byTarget = await adminClient.GetAsync(
            $"/api/projects/{project.Id}/links?targetType=party&targetId={partyId}");
        Assert.Equal(HttpStatusCode.OK, byTarget.StatusCode);
        Assert.Single((await byTarget.Content.ReadFromJsonAsync<List<DocumentLinkDto>>())!);

        // SiteEngineer: Party KYC create denied (no customers.read) and identity link list denied.
        var siteClient = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        await AttachCsrfTokenAsync(siteClient);
        await CompleteMandatoryPasswordChangeAsync(siteClient, "site.links", "SitePass#2026", "SitePersonal#2026");

        var deniedKycCreate = await siteClient.PostAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{passport.Id}/links",
            new CreateDocumentLinkRequest("PARTY_KYC", null, null, null, null, null, partyId));
        Assert.Equal(HttpStatusCode.Forbidden, deniedKycCreate.StatusCode);
        Assert.Equal("DOCUMENT_LINK_CREATE_DENIED", (await deniedKycCreate.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);

        var deniedIdentityList = await siteClient.GetAsync($"/api/projects/{project.Id}/documents/{passport.Id}/links");
        Assert.Equal(HttpStatusCode.Forbidden, deniedIdentityList.StatusCode);
        Assert.Equal("DOCUMENT_LINK_ACCESS_DENIED", (await deniedIdentityList.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);

        // The ordinary document's links stay visible to the same actor.
        var visibleList = await siteClient.GetAsync($"/api/projects/{project.Id}/documents/{note.Id}/links");
        Assert.Equal(HttpStatusCode.OK, visibleList.StatusCode);
        Assert.Empty((await visibleList.Content.ReadFromJsonAsync<List<DocumentLinkDto>>())!);

        // Project-wide reverse lookup hides the KYC link from SiteEngineer.
        var siteAll = await siteClient.GetAsync($"/api/projects/{project.Id}/links");
        Assert.Equal(HttpStatusCode.OK, siteAll.StatusCode);
        Assert.Empty((await siteAll.Content.ReadFromJsonAsync<List<DocumentLinkDto>>())!);

        // IDOR: a link id from another file is not supersedeable through this file.
        var idor = await adminClient.PostAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{note.Id}/links/{link.Id}/supersede",
            new SupersedeDocumentLinkRequest("wrong file"));
        Assert.Equal(HttpStatusCode.NotFound, idor.StatusCode);
        Assert.Equal("DOCUMENT_LINK_NOT_FOUND", (await idor.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Contains(await db.AuditLogs.ToListAsync(), a =>
                a.EventType == "DOCUMENT_LINK_CREATED" && a.TargetEntityId == link.Id.ToString());
            Assert.Contains(await db.AuditLogs.ToListAsync(), a =>
                a.EventType == "DOCUMENT_LINK_SUPERSEDED" && a.TargetEntityId == link.Id.ToString());
            Assert.Contains(await db.AuditLogs.ToListAsync(), a =>
                a.EventType == "DOCUMENT_LINK_CREATE_DENIED" && a.ActorUserId == siteUser.Id);
            Assert.Contains(await db.AuditLogs.ToListAsync(), a =>
                a.EventType == "DOCUMENT_LINK_ACCESS_DENIED" && a.ActorUserId == siteUser.Id);
        }
    }
}
