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

    private static async Task AssertPostgresFailureAsync(
        Func<Task> operation,
        string expectedSqlState,
        string expectedMessage)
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
            $"Expected PostgreSQL {expectedSqlState} containing '{expectedMessage}', but got '{exception?.GetType().FullName ?? "no exception"}'.");
        Assert.Equal(expectedSqlState, postgresException!.SqlState);
        Assert.Contains(expectedMessage, postgresException.Message);
    }

    private const string PreviousMigrationId = "20261128120000_ClassifyLegacyProjectDocuments";
    private const string LifecycleMigrationId = "20261211180000_StoredFileMetadataLifecycle";

    [Fact]
    public async Task StoredFileMetadataLifecycleMigration_UpBackfillsActive_DownUpStaysReadable()
    {
        var runtime = await _fixture.CreateIsolatedDatabaseConnectionStringAsync(PreviousMigrationId);
        var owner = _fixture.GetMigrationConnectionString(runtime);
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(runtime).Options;
        var ownerOptions = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(owner).Options;
        var now = DateTimeOffset.UtcNow;
        Guid userId;
        Guid projectId;
        await using (var db = new AppDbContext(options))
        {
            var user = User.CreateEmployee("lifecycle.mig", "Lifecycle Migration", "lifecycle.mig@example.dz", null, "test-hash", "fr", now);
            db.Users.Add(user);
            await db.SaveChangesAsync();
            userId = user.Id;
            var project = Project.Create("LIFECYCLE-MIG", "مشروع", "Projet", "16", "Alger", "Hydra", null, null, null, null,
                ProjectStatus.Planning, 0m, 0, 0, userId, now);
            db.Projects.Add(project);
            await db.SaveChangesAsync();
            projectId = project.Id;
        }

        var legacyId = Guid.NewGuid();
        await using (var connection = new Npgsql.NpgsqlConnection(owner))
        {
            await connection.OpenAsync();
            await using var command = new Npgsql.NpgsqlCommand("""
                INSERT INTO stored_files (id, original_file_name, stored_relative_path, content_type, size_bytes,
                    sha256_checksum, category, scope, project_id, uploaded_by_user_id, created_at_utc, updated_at_utc, concurrency_stamp,
                    is_customer_identity_sensitive, requires_sensitivity_review)
                VALUES (@id, 'legacy.txt', 'legacy/lifecycle.txt', 'text/plain', 1, @hash, 'Other', 'Project', @project, @user, @now, @now, @stamp, FALSE, FALSE);
                """, connection);
            command.Parameters.AddWithValue("id", legacyId);
            command.Parameters.AddWithValue("hash", new string('a', 64));
            command.Parameters.AddWithValue("project", projectId);
            command.Parameters.AddWithValue("user", userId);
            command.Parameters.AddWithValue("now", now);
            command.Parameters.AddWithValue("stamp", Guid.NewGuid());
            Assert.Equal(1, await command.ExecuteNonQueryAsync());
        }

        // Up: every pre-existing row is backfilled as an active document.
        await using (var db = new AppDbContext(ownerOptions))
        {
            await db.Database.MigrateAsync();
            var file = await db.StoredFiles.AsNoTracking().SingleAsync(f => f.Id == legacyId);
            Assert.Equal(StoredFileLifecycleState.Active, file.LifecycleState);
            Assert.Null(file.RetentionClass);
            Assert.Null(file.ArchivedAtUtc);
            Assert.Null(file.RestoredAtUtc);
            Assert.Equal("Other", file.Category);

            // Contract checks: an incomplete archive episode must not commit.
            await Assert.ThrowsAsync<Npgsql.PostgresException>(() => db.Database.ExecuteSqlRawAsync(
                "UPDATE stored_files SET lifecycle_state = 'Archived' WHERE id = {0}", legacyId));
            await Assert.ThrowsAsync<Npgsql.PostgresException>(() => db.Database.ExecuteSqlRawAsync(
                "UPDATE stored_files SET restored_at_utc = now() WHERE id = {0}", legacyId));
        }

        // Down must fail closed once the migration has recorded non-default lifecycle metadata.
        // Otherwise a subsequent Up would backfill the archived file as Active and expose it.
        await using (var db = new AppDbContext(ownerOptions))
        {
            var migrator = db.GetService<IMigrator>();

            // Isolate the P2-01 rollback test from the separate P2-02 DocumentLinks.Down.
            // This fixture has no links; return to the P2-01 migration before exercising it.
            await migrator.MigrateAsync(LifecycleMigrationId);

            await db.Database.ExecuteSqlRawAsync(
                """
                UPDATE stored_files
                SET lifecycle_state = 'Archived',
                    archived_at_utc = {1},
                    archived_by_user_id = {2},
                    archive_reason = 'Rollback safety probe',
                    retention_class = 'manual-review-only'
                WHERE id = {0}
                """,
                legacyId, now, userId);

            await AssertPostgresFailureAsync(
                () => migrator.MigrateAsync(PreviousMigrationId),
                "55000",
                "Cannot roll back StoredFileMetadataLifecycle");

            var stillArchived = await db.StoredFiles.AsNoTracking().SingleAsync(file => file.Id == legacyId);
            Assert.Equal(StoredFileLifecycleState.Archived, stillArchived.LifecycleState);
            Assert.Equal("manual-review-only", stillArchived.RetentionClass);
            Assert.Equal("Rollback safety probe", stillArchived.ArchiveReason);

            // A manual retention label alone is also non-default state and must not be dropped.
            await db.Database.ExecuteSqlRawAsync(
                """
                UPDATE stored_files
                SET lifecycle_state = 'Active',
                    archived_at_utc = NULL,
                    archived_by_user_id = NULL,
                    archive_reason = NULL
                WHERE id = {0}
                """,
                legacyId);
            await AssertPostgresFailureAsync(
                () => migrator.MigrateAsync(PreviousMigrationId),
                "55000",
                "Cannot roll back StoredFileMetadataLifecycle");

            // Restore history remains material even when the file is Active.
            await db.Database.ExecuteSqlRawAsync(
                """
                UPDATE stored_files
                SET retention_class = NULL,
                    restored_at_utc = {1},
                    restored_by_user_id = {2},
                    restore_reason = 'Restore history rollback probe'
                WHERE id = {0}
                """,
                legacyId, now, userId);
            await AssertPostgresFailureAsync(
                () => migrator.MigrateAsync(PreviousMigrationId),
                "55000",
                "Cannot roll back StoredFileMetadataLifecycle");
            var stillRestored = await db.StoredFiles.AsNoTracking().SingleAsync(file => file.Id == legacyId);
            Assert.Equal(StoredFileLifecycleState.Active, stillRestored.LifecycleState);
            Assert.NotNull(stillRestored.RestoredAtUtc);
            Assert.Equal("Restore history rollback probe", stillRestored.RestoreReason);

            // Once every new column is at its migration default, the legacy rollback is safe.
            await db.Database.ExecuteSqlRawAsync(
                """
                UPDATE stored_files
                SET restored_at_utc = NULL,
                    restored_by_user_id = NULL,
                    restore_reason = NULL
                WHERE id = {0}
                """,
                legacyId);
            await migrator.MigrateAsync(PreviousMigrationId);

            await using var connection = new Npgsql.NpgsqlConnection(owner);
            await connection.OpenAsync();
            await using var command = new Npgsql.NpgsqlCommand("""
                INSERT INTO stored_files (id, original_file_name, stored_relative_path, content_type, size_bytes,
                    sha256_checksum, category, scope, project_id, uploaded_by_user_id, created_at_utc, updated_at_utc, concurrency_stamp,
                    is_customer_identity_sensitive, requires_sensitivity_review)
                VALUES (@id, 'post-down.txt', 'legacy/post-down.txt', 'text/plain', 1, @hash, 'Other', 'Project', @project, @user, @now, @now, @stamp, FALSE, FALSE);
                """, connection);
            command.Parameters.AddWithValue("id", Guid.NewGuid());
            command.Parameters.AddWithValue("hash", new string('b', 64));
            command.Parameters.AddWithValue("project", projectId);
            command.Parameters.AddWithValue("user", userId);
            command.Parameters.AddWithValue("now", now);
            command.Parameters.AddWithValue("stamp", Guid.NewGuid());
            Assert.Equal(1, await command.ExecuteNonQueryAsync());
        }

        // Up again: schema is stable and both legacy rows remain readable.
        await using (var db = new AppDbContext(ownerOptions))
        {
            await db.Database.MigrateAsync();
            var files = await db.StoredFiles.AsNoTracking().ToListAsync();
            Assert.Equal(2, files.Count);
            Assert.All(files, f => Assert.Equal(StoredFileLifecycleState.Active, f.LifecycleState));
        }
    }

    [Fact]
    public async Task StoredFileMetadataEdit_ReclassificationGates_EnforcedEndToEnd()
    {
        var connStr = await _fixture.CreateIsolatedDatabaseConnectionStringAsync();
        var tempRoot = Path.Combine(Path.GetTempPath(), $"promogest_lifecycle_meta_{Guid.NewGuid():N}");

        await using var factory = CreateFactory(connStr, tempRoot);
        using var adminClient = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        await AttachCsrfTokenAsync(adminClient);
        Assert.Equal(HttpStatusCode.Created, (await adminClient.PostAsJsonAsync("/api/setup/initialize", ValidInitRequest())).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await adminClient.PostAsJsonAsync("/api/auth/login", new LoginRequest("sysadmin", "AtlasAdmin#2026"))).StatusCode);
        await AttachCsrfTokenAsync(adminClient);

        var projectResp = await adminClient.PostAsJsonAsync("/api/projects", new CreateProjectRequest(
            "PRJ-LIFE-01", "مشروع دورة حياة الوثائق", "Projet Cycle de vie documentaire", "16", "Alger", "Hydra",
            null, null, null, null, "Planning", 0m, 1, 10));
        Assert.Equal(HttpStatusCode.Created, projectResp.StatusCode);
        var project = await projectResp.Content.ReadFromJsonAsync<ProjectDto>();

        var siteResp = await adminClient.PostAsJsonAsync("/api/users", new CreateEmployeeRequest(
            "site.life", "Site Lifecycle", "site.life@atlasimmo.dz", null, "SitePass#2026", "fr", new[] { Role.SiteEngineerCode }));
        Assert.Equal(HttpStatusCode.Created, siteResp.StatusCode);
        var siteUser = await siteResp.Content.ReadFromJsonAsync<UserDto>();

        Assert.Equal(HttpStatusCode.OK, (await adminClient.PutAsJsonAsync(
            $"/api/projects/{project!.Id}/members",
            new AssignProjectMemberRequest(siteUser!.Id, "SiteSupervisor", false, false, true, true))).StatusCode);

        Guid docId;
        Guid docStamp;
        string docSha;
        using (var form = new MultipartFormDataContent())
        {
            form.Add(new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes("plan-content-v1")), "file", "plan.txt");
            form.Add(new StringContent("Other"), "category");
            form.Add(new StringContent("false"), "isCustomerIdentitySensitive");
            form.Add(new StringContent("Original note"), "description");
            var upload = await adminClient.PostAsync($"/api/projects/{project.Id}/documents", form);
            Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
            var doc = await upload.Content.ReadFromJsonAsync<ProjectDocumentDto>();
            docId = doc!.Id;
            docStamp = doc.ConcurrencyStamp;
            docSha = doc.Sha256Checksum;
            Assert.Equal("Active", doc.LifecycleState);
            Assert.Null(doc.RetentionClass);
        }

        // Case 1: metadata edit succeeds, bytes metadata is untouched, audit is written.
        var edit = await adminClient.PutAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{docId}",
            new UpdateProjectDocumentMetadataRequest("Dossier mis à jour", "Financial", "statutory-7y", docStamp));
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        var edited = await edit.Content.ReadFromJsonAsync<ProjectDocumentDto>();
        Assert.Equal("Dossier mis à jour", edited!.Description);
        Assert.Equal("Financial", edited.Category);
        Assert.Equal("statutory-7y", edited.RetentionClass);
        Assert.Equal(docSha, edited.Sha256Checksum);
        Assert.NotEqual(docStamp, edited.ConcurrencyStamp);

        // Case 2: a stale stamp is rejected with a specific conflict.
        var stale = await adminClient.PutAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{docId}",
            new UpdateProjectDocumentMetadataRequest("Too late", null, null, docStamp));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        var staleError = await stale.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.Equal("FILE_STALE_METADATA_UPDATE", staleError!.Code);

        // Case 3: reclassification through a capability gate the actor cannot pass.
        var siteClient = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        await AttachCsrfTokenAsync(siteClient);
        await CompleteMandatoryPasswordChangeAsync(siteClient, "site.life", "SitePass#2026", "SitePersonal#2026");
        var deniedReclass = await siteClient.PutAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{docId}",
            new UpdateProjectDocumentMetadataRequest(null, "Commercial", null, edited.ConcurrencyStamp));
        Assert.Equal(HttpStatusCode.Forbidden, deniedReclass.StatusCode);
        var deniedError = await deniedReclass.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.Equal("FILE_RECLASSIFY_DENIED", deniedError!.Code);

        // The same actor may reclassify into a category whose read gate is satisfiable.
        var allowedReclass = await siteClient.PutAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{docId}",
            new UpdateProjectDocumentMetadataRequest(null, "Other", null, edited.ConcurrencyStamp));
        Assert.Equal(HttpStatusCode.OK, allowedReclass.StatusCode);
        var reclassified = await allowedReclass.Content.ReadFromJsonAsync<ProjectDocumentDto>();
        Assert.Equal("Other", reclassified!.Category);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Contains(await db.AuditLogs.ToListAsync(), a =>
                a.EventType == "FILE_METADATA_UPDATED" && a.TargetEntityId == docId.ToString());
            Assert.Contains(await db.AuditLogs.ToListAsync(), a =>
                a.EventType == "FILE_RECLASSIFY_DENIED" &&
                a.ActorUserId == siteUser.Id &&
                a.TargetEntityId == docId.ToString());
        }
    }

    [Fact]
    public async Task StoredFileArchiveRestore_HidesArchived_RejectsHardDelete_EndToEnd()
    {
        var connStr = await _fixture.CreateIsolatedDatabaseConnectionStringAsync();
        var tempRoot = Path.Combine(Path.GetTempPath(), $"promogest_lifecycle_archive_{Guid.NewGuid():N}");

        await using var factory = CreateFactory(connStr, tempRoot);
        using var adminClient = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        await AttachCsrfTokenAsync(adminClient);
        Assert.Equal(HttpStatusCode.Created, (await adminClient.PostAsJsonAsync("/api/setup/initialize", ValidInitRequest())).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await adminClient.PostAsJsonAsync("/api/auth/login", new LoginRequest("sysadmin", "AtlasAdmin#2026"))).StatusCode);
        await AttachCsrfTokenAsync(adminClient);

        var projectResp = await adminClient.PostAsJsonAsync("/api/projects", new CreateProjectRequest(
            "PRJ-LIFE-02", "مشروع الأرشفة", "Projet Archivage", "16", "Alger", "Hydra",
            null, null, null, null, "Planning", 0m, 1, 10));
        Assert.Equal(HttpStatusCode.Created, projectResp.StatusCode);
        var project = await projectResp.Content.ReadFromJsonAsync<ProjectDto>();

        var surveyorResp = await adminClient.PostAsJsonAsync("/api/users", new CreateEmployeeRequest(
            "surveyor.life", "Surveyor Lifecycle", "surveyor.life@atlasimmo.dz", null, "SurveyPass#2026", "fr", new[] { Role.SiteEngineerCode }));
        Assert.Equal(HttpStatusCode.Created, surveyorResp.StatusCode);
        var surveyor = await surveyorResp.Content.ReadFromJsonAsync<UserDto>();

        // No document-management capability: cannot write, cannot list archived.
        Assert.Equal(HttpStatusCode.OK, (await adminClient.PutAsJsonAsync(
            $"/api/projects/{project!.Id}/members",
            new AssignProjectMemberRequest(surveyor!.Id, "SiteSupervisor", false, false, true, false))).StatusCode);

        Guid docId;
        using (var form = new MultipartFormDataContent())
        {
            form.Add(new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes("archive-me")), "file", "note.txt");
            form.Add(new StringContent("Other"), "category");
            form.Add(new StringContent("false"), "isCustomerIdentitySensitive");
            var upload = await adminClient.PostAsync($"/api/projects/{project.Id}/documents", form);
            Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
            docId = (await upload.Content.ReadFromJsonAsync<ProjectDocumentDto>())!.Id;
        }

        var defaultList = await adminClient.GetFromJsonAsync<List<ProjectDocumentDto>>($"/api/projects/{project.Id}/documents");
        var current = defaultList!.Single(d => d.Id == docId);

        // An archive reason is mandatory.
        var noReason = await adminClient.PostAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{docId}/archive",
            new ArchiveProjectDocumentRequest("  ", current.ConcurrencyStamp));
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);
        Assert.Equal("FILE_ARCHIVE_REASON_REQUIRED", (await noReason.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);

        // Archive succeeds and the default listing hides the document.
        var archive = await adminClient.PostAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{docId}/archive",
            new ArchiveProjectDocumentRequest("Superseded revision", current.ConcurrencyStamp));
        Assert.Equal(HttpStatusCode.OK, archive.StatusCode);
        var archived = await archive.Content.ReadFromJsonAsync<ProjectDocumentDto>();
        Assert.Equal("Archived", archived!.LifecycleState);
        Assert.NotNull(archived.ArchivedAtUtc);

        var activeList = await adminClient.GetFromJsonAsync<List<ProjectDocumentDto>>($"/api/projects/{project.Id}/documents");
        Assert.DoesNotContain(activeList!, d => d.Id == docId);

        var archivedList = await adminClient.GetFromJsonAsync<List<ProjectDocumentDto>>($"/api/projects/{project.Id}/documents?includeArchived=true");
        Assert.Contains(archivedList!, d => d.Id == docId);

        // includeArchived is restricted to administrators and document managers.
        var surveyorClient = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        await AttachCsrfTokenAsync(surveyorClient);
        await CompleteMandatoryPasswordChangeAsync(surveyorClient, "surveyor.life", "SurveyPass#2026", "SurveyPersonal#2026");
        var forbiddenArchived = await surveyorClient.GetAsync($"/api/projects/{project.Id}/documents?includeArchived=true");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenArchived.StatusCode);
        Assert.Equal("FILE_ARCHIVE_LIST_FORBIDDEN", (await forbiddenArchived.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);
        var surveyorList = await surveyorClient.GetFromJsonAsync<List<ProjectDocumentDto>>($"/api/projects/{project.Id}/documents");
        Assert.DoesNotContain(surveyorList!, d => d.Id == docId);

        // Case 7: downloading an archived document still passes the SHA-256 check.
        Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync($"/api/projects/{project.Id}/documents/{docId}/download")).StatusCode);

        // Description edits stay allowed while archived; category is frozen.
        var frozenEdit = await adminClient.PutAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{docId}",
            new UpdateProjectDocumentMetadataRequest("Kept for litigation", null, "legal-hold", archived.ConcurrencyStamp));
        Assert.Equal(HttpStatusCode.OK, frozenEdit.StatusCode);
        var frozen = await frozenEdit.Content.ReadFromJsonAsync<ProjectDocumentDto>();
        Assert.Equal("legal-hold", frozen!.RetentionClass);
        var frozenReclass = await adminClient.PutAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{docId}",
            new UpdateProjectDocumentMetadataRequest(null, "Legal", null, frozen.ConcurrencyStamp));
        Assert.Equal(HttpStatusCode.Conflict, frozenReclass.StatusCode);
        Assert.Equal("FILE_ARCHIVED_METADATA_FROZEN", (await frozenReclass.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);

        // Case 5: restore, double restore, re-archive episode.
        var restore = await adminClient.PostAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{docId}/restore",
            new RestoreProjectDocumentRequest("Needed again", frozen.ConcurrencyStamp));
        Assert.Equal(HttpStatusCode.OK, restore.StatusCode);
        var restored = await restore.Content.ReadFromJsonAsync<ProjectDocumentDto>();
        Assert.Equal("Active", restored!.LifecycleState);
        Assert.NotNull(restored.RestoredAtUtc);

        var doubleRestore = await adminClient.PostAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{docId}/restore",
            new RestoreProjectDocumentRequest("Again", restored.ConcurrencyStamp));
        Assert.Equal(HttpStatusCode.Conflict, doubleRestore.StatusCode);
        Assert.Equal("FILE_NOT_ARCHIVED", (await doubleRestore.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);

        var reArchive = await adminClient.PostAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{docId}/archive",
            new ArchiveProjectDocumentRequest("Second archive episode", restored.ConcurrencyStamp));
        Assert.Equal(HttpStatusCode.OK, reArchive.StatusCode);
        Assert.Equal("Archived", (await reArchive.Content.ReadFromJsonAsync<ProjectDocumentDto>())!.LifecycleState);

        // Hard delete is rejected on the API surface; the audit trail is never truncated.
        var delete = await adminClient.DeleteAsync($"/api/projects/{project.Id}/documents/{docId}");
        Assert.Equal(HttpStatusCode.MethodNotAllowed, delete.StatusCode);
        Assert.Equal("FILE_HARD_DELETE_NOT_SUPPORTED", (await delete.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var events = (await db.AuditLogs.ToListAsync()).Select(a => a.EventType).ToList();
            Assert.Contains("FILE_ARCHIVED", events);
            Assert.Contains("FILE_RESTORED", events);
        }
    }

    [Fact]
    public async Task StoredFileLifecycle_CustomerIdentityIsolation_EnforcedOnEveryPath()
    {
        var connStr = await _fixture.CreateIsolatedDatabaseConnectionStringAsync();
        var tempRoot = Path.Combine(Path.GetTempPath(), $"promogest_lifecycle_pii_{Guid.NewGuid():N}");

        await using var factory = CreateFactory(connStr, tempRoot);
        using var adminClient = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        await AttachCsrfTokenAsync(adminClient);
        Assert.Equal(HttpStatusCode.Created, (await adminClient.PostAsJsonAsync("/api/setup/initialize", ValidInitRequest())).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await adminClient.PostAsJsonAsync("/api/auth/login", new LoginRequest("sysadmin", "AtlasAdmin#2026"))).StatusCode);
        await AttachCsrfTokenAsync(adminClient);

        var projectResp = await adminClient.PostAsJsonAsync("/api/projects", new CreateProjectRequest(
            "PRJ-LIFE-03", "مشروع وثائق الهوية", "Projet Pièces d'identité", "16", "Alger", "Hydra",
            null, null, null, null, "Planning", 0m, 1, 10));
        Assert.Equal(HttpStatusCode.Created, projectResp.StatusCode);
        var project = await projectResp.Content.ReadFromJsonAsync<ProjectDto>();

        var siteResp = await adminClient.PostAsJsonAsync("/api/users", new CreateEmployeeRequest(
            "site.pii.life", "Site PII Lifecycle", "site.pii.life@atlasimmo.dz", null, "SitePass#2026", "fr", new[] { Role.SiteEngineerCode }));
        Assert.Equal(HttpStatusCode.Created, siteResp.StatusCode);
        var siteUser = await siteResp.Content.ReadFromJsonAsync<UserDto>();
        Assert.Equal(HttpStatusCode.OK, (await adminClient.PutAsJsonAsync(
            $"/api/projects/{project!.Id}/members",
            new AssignProjectMemberRequest(siteUser!.Id, "SiteSupervisor", false, false, true, true))).StatusCode);

        // Unspecified uploads are identity documents by default.
        Guid identityDocId;
        using (var form = new MultipartFormDataContent())
        {
            form.Add(new ByteArrayContent(new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31 }), "file", "cni-life.pdf");
            form.Add(new StringContent("Other"), "category");
            var upload = await adminClient.PostAsync($"/api/projects/{project.Id}/documents", form);
            Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
            var doc = await upload.Content.ReadFromJsonAsync<ProjectDocumentDto>();
            identityDocId = doc!.Id;
            Assert.True(doc.IsCustomerIdentitySensitive);
        }

        using var siteClient = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        await AttachCsrfTokenAsync(siteClient);
        await CompleteMandatoryPasswordChangeAsync(siteClient, "site.pii.life", "SitePass#2026", "SitePersonal#2026");
        var siteSession = await siteClient.GetFromJsonAsync<SessionResponse>("/api/auth/me");
        Assert.DoesNotContain("customers.read", siteSession!.User.Permissions);

        // Case 6: without customers.read the identity file rejects edit, archive and download.
        var list = await adminClient.GetFromJsonAsync<List<ProjectDocumentDto>>($"/api/projects/{project.Id}/documents");
        var identityStamp = list!.Single(d => d.Id == identityDocId).ConcurrencyStamp;

        var editDenied = await siteClient.PutAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{identityDocId}",
            new UpdateProjectDocumentMetadataRequest("Should not stick", null, null, identityStamp));
        Assert.Equal(HttpStatusCode.Forbidden, editDenied.StatusCode);
        Assert.Equal("PROJECT_DOCUMENT_ACCESS_DENIED", (await editDenied.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);

        var archiveDenied = await siteClient.PostAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{identityDocId}/archive",
            new ArchiveProjectDocumentRequest("Attempt", identityStamp));
        Assert.Equal(HttpStatusCode.Forbidden, archiveDenied.StatusCode);
        Assert.Equal("PROJECT_DOCUMENT_ACCESS_DENIED", (await archiveDenied.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);

        Assert.Equal(HttpStatusCode.Forbidden, (await siteClient.GetAsync($"/api/projects/{project.Id}/documents/{identityDocId}/download")).StatusCode);

        // Category-gate lifecycle denial: Financial requires the financial capability.
        Guid financialDocId;
        using (var form = new MultipartFormDataContent())
        {
            form.Add(new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes("ledger")), "file", "ledger.txt");
            form.Add(new StringContent("Financial"), "category");
            form.Add(new StringContent("false"), "isCustomerIdentitySensitive");
            var upload = await adminClient.PostAsync($"/api/projects/{project.Id}/documents", form);
            Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
            financialDocId = (await upload.Content.ReadFromJsonAsync<ProjectDocumentDto>())!.Id;
        }
        var financialList = await adminClient.GetFromJsonAsync<List<ProjectDocumentDto>>($"/api/projects/{project.Id}/documents");
        var financialStamp = financialList!.Single(d => d.Id == financialDocId).ConcurrencyStamp;

        var financeArchiveDenied = await siteClient.PostAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{financialDocId}/archive",
            new ArchiveProjectDocumentRequest("Attempt", financialStamp));
        Assert.Equal(HttpStatusCode.Forbidden, financeArchiveDenied.StatusCode);
        Assert.Equal("FILE_ARCHIVE_DENIED", (await financeArchiveDenied.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);

        var adminArchive = await adminClient.PostAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{financialDocId}/archive",
            new ArchiveProjectDocumentRequest("Year-end close", financialStamp));
        Assert.Equal(HttpStatusCode.OK, adminArchive.StatusCode);
        var archivedFinancial = await adminArchive.Content.ReadFromJsonAsync<ProjectDocumentDto>();

        var restoreDenied = await siteClient.PostAsJsonAsync(
            $"/api/projects/{project.Id}/documents/{financialDocId}/restore",
            new RestoreProjectDocumentRequest("Attempt", archivedFinancial!.ConcurrencyStamp));
        Assert.Equal(HttpStatusCode.Forbidden, restoreDenied.StatusCode);
        Assert.Equal("FILE_RESTORE_DENIED", (await restoreDenied.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Contains(await db.AuditLogs.ToListAsync(), a =>
                a.EventType == "ACCESS_DENIED" &&
                a.ActorUserId == siteUser.Id &&
                a.TargetEntityId == identityDocId.ToString());
            Assert.Contains(await db.AuditLogs.ToListAsync(), a =>
                a.EventType == "FILE_ARCHIVE_DENIED" && a.TargetEntityId == financialDocId.ToString());
            Assert.Contains(await db.AuditLogs.ToListAsync(), a =>
                a.EventType == "FILE_RESTORE_DENIED" && a.TargetEntityId == financialDocId.ToString());
        }
    }
}
