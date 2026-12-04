using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PromoGest.Contracts.Auth;
using PromoGest.Contracts.Common;
using PromoGest.Contracts.Projects;
using PromoGest.Contracts.Users;
using PromoGest.Domain.Entities;
using PromoGest.Infrastructure.Persistence;
using Xunit;

namespace PromoGest.IntegrationTests;

public sealed partial class PostgresEndToEndTests
{
    [Fact]
    public async Task ProjectDirectory_DeterministicOrderingWildcardEscapingClampingAndScope_VerifiedOnPostgres18()
    {
        var connStr = await _fixture.CreateIsolatedDatabaseConnectionStringAsync();
        var tempRoot = Path.Combine(Path.GetTempPath(), $"promogest_dir_p149_{Guid.NewGuid():N}");

        await using var factory = CreateFactory(connStr, tempRoot);
        using var adminClient = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        await AttachCsrfTokenAsync(adminClient);

        Assert.Equal(HttpStatusCode.Created, (await adminClient.PostAsJsonAsync("/api/setup/initialize", ValidInitRequest())).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await adminClient.PostAsJsonAsync("/api/auth/login", new LoginRequest("sysadmin", "AtlasAdmin#2026"))).StatusCode);
        await AttachCsrfTokenAsync(adminClient);

        // Seed 5 projects with controlled bilingual labels, statuses, and SQL LIKE literal wildcards (% and _).
        var specs = new[]
        {
            new CreateProjectRequest("DIR-16-001", "إقامة الهضاب", "Résidence Plateaux", "16", "Alger", "Hydra", null, null, null, null, "Planning", 0m, 1, 10),
            new CreateProjectRequest("DIR-31-002", "حي النور 100% عربي", "Cité Lumière 100% Alger", "31", "Oran", "Bir El Djir", null, null, null, null, "UnderConstruction", 0m, 2, 20),
            new CreateProjectRequest("DIR-25-003", "مشروع_خاص قسنطينة", "Projet_Special Constantine", "25", "Constantine", "El Khroub", null, null, null, null, "UnderConstruction", 0m, 3, 30),
            new CreateProjectRequest("DIR-09-004", "برج البليدة", "Tour Blida", "09", "Blida", "Ouled Yaich", null, null, null, null, "Commercialization", 0m, 4, 40),
            new CreateProjectRequest("DIR-16-005", "حدائق باب الزوار", "Jardins Bab Ezzouar", "16", "Alger", "Bab Ezzouar", null, null, null, null, "Delivered", 0m, 5, 50),
        };

        var created = new List<ProjectDto>(specs.Length);
        foreach (var spec in specs)
        {
            var resp = await adminClient.PostAsJsonAsync("/api/projects", spec);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            var dto = await resp.Content.ReadFromJsonAsync<ProjectDto>();
            Assert.NotNull(dto);
            created.Add(dto!);
        }

        // Force identical CreatedAtUtc on the first 3 projects via owner migration connection
        // to prove PostgreSQL deterministic tie-breaking (CreatedAtUtc DESC, Id ASC).
        var tiedTimestamp = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var newerTimestamp = tiedTimestamp.AddHours(2);
        var oldestTimestamp = tiedTimestamp.AddHours(-2);

        var tiedIds = created.Take(3).Select(p => p.Id).OrderBy(id => id).ToArray();
        var newestId = created[3].Id;
        var oldestId = created[4].Id;

        var migrationConn = _fixture.GetMigrationConnectionString(connStr);
        var ownerOptions = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(migrationConn).Options;
        await using (var ownerDb = new AppDbContext(ownerOptions))
        {
            await ownerDb.Projects
                .Where(p => tiedIds.Contains(p.Id))
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.CreatedAtUtc, tiedTimestamp));
            await ownerDb.Projects
                .Where(p => p.Id == newestId)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.CreatedAtUtc, newerTimestamp));
            await ownerDb.Projects
                .Where(p => p.Id == oldestId)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.CreatedAtUtc, oldestTimestamp));
        }

        var expectedOrder = new[] { newestId, tiedIds[0], tiedIds[1], tiedIds[2], oldestId };

        // Page 1, 2, 3 with pageSize=2 verify TotalCount before slice and exact tie-breaker order.
        var page1 = await adminClient.GetFromJsonAsync<ProjectDirectoryPageDto>("/api/projects/directory?page=1&pageSize=2");
        var page2 = await adminClient.GetFromJsonAsync<ProjectDirectoryPageDto>("/api/projects/directory?page=2&pageSize=2");
        var page3 = await adminClient.GetFromJsonAsync<ProjectDirectoryPageDto>("/api/projects/directory?page=3&pageSize=2");

        Assert.NotNull(page1);
        Assert.NotNull(page2);
        Assert.NotNull(page3);
        Assert.Equal(5, page1!.TotalCount);
        Assert.Equal(3, page1.TotalPages);
        Assert.Equal(5, page2!.TotalCount);
        Assert.Equal(3, page2.TotalPages);
        Assert.Equal(5, page3!.TotalCount);
        Assert.Equal(3, page3.TotalPages);

        var observedOrder = page1.Items.Select(p => p.Id)
            .Concat(page2.Items.Select(p => p.Id))
            .Concat(page3.Items.Select(p => p.Id))
            .ToArray();
        Assert.Equal(expectedOrder, observedOrder);

        // Requesting a page past TotalPages clamps cleanly to the last page.
        var clampedPage = await adminClient.GetFromJsonAsync<ProjectDirectoryPageDto>("/api/projects/directory?page=99&pageSize=2");
        Assert.NotNull(clampedPage);
        Assert.Equal(3, clampedPage!.Page);
        Assert.Equal(3, clampedPage.TotalPages);
        Assert.Equal(5, clampedPage.TotalCount);
        Assert.Equal(oldestId, Assert.Single(clampedPage.Items).Id);

        // Literal SQL LIKE wildcard escaping (% and _ must not match unrelated rows).
        var percentSearch = await adminClient.GetFromJsonAsync<ProjectDirectoryPageDto>(
            "/api/projects/directory?q=" + Uri.EscapeDataString("100%"));
        Assert.NotNull(percentSearch);
        Assert.Equal(1, percentSearch!.TotalCount);
        Assert.Equal(created[1].Id, Assert.Single(percentSearch.Items).Id);

        var underscoreSearch = await adminClient.GetFromJsonAsync<ProjectDirectoryPageDto>(
            "/api/projects/directory?q=" + Uri.EscapeDataString("Projet_Special"));
        Assert.NotNull(underscoreSearch);
        Assert.Equal(1, underscoreSearch!.TotalCount);
        Assert.Equal(created[2].Id, Assert.Single(underscoreSearch.Items).Id);

        // Bilingual search + status filtering combined.
        var arabicSearch = await adminClient.GetFromJsonAsync<ProjectDirectoryPageDto>(
            "/api/projects/directory?q=" + Uri.EscapeDataString("البليدة") + "&status=Commercialization");
        Assert.NotNull(arabicSearch);
        Assert.Equal(1, arabicSearch!.TotalCount);
        Assert.Equal(created[3].Id, Assert.Single(arabicSearch.Items).Id);

        var combinedStatus = await adminClient.GetFromJsonAsync<ProjectDirectoryPageDto>(
            "/api/projects/directory?status=UnderConstruction&page=1&pageSize=10");
        Assert.NotNull(combinedStatus);
        Assert.Equal(2, combinedStatus!.TotalCount);
        Assert.All(combinedStatus.Items, item => Assert.Equal("UnderConstruction", item.Status));

        // Invalid pagination and invalid status return structured 400 errors.
        foreach (var invalidUrl in new[]
        {
            "/api/projects/directory?page=0&pageSize=25",
            "/api/projects/directory?page=-1&pageSize=25",
            "/api/projects/directory?page=1&pageSize=0",
            "/api/projects/directory?page=1&pageSize=101"
        })
        {
            var invalidResp = await adminClient.GetAsync(invalidUrl);
            Assert.Equal(HttpStatusCode.BadRequest, invalidResp.StatusCode);
            var err = await invalidResp.Content.ReadFromJsonAsync<ApiErrorResponse>();
            Assert.Equal("PROJECT_PAGINATION_INVALID", err!.Code);
        }

        var invalidStatusResp = await adminClient.GetAsync("/api/projects/directory?status=InvalidStatus");
        Assert.Equal(HttpStatusCode.BadRequest, invalidStatusResp.StatusCode);
        var invalidStatusErr = await invalidStatusResp.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.Equal("PROJECT_STATUS_INVALID", invalidStatusErr!.Code);

        // Non-admin actor sees only explicitly assigned projects across search, count, and pages;
        // unassigned projects remain isolated (0 directory results and 403 on direct ID access).
        var restrictedResp = await adminClient.PostAsJsonAsync("/api/users", new CreateEmployeeRequest(
            "dir.reader",
            "Directory Reader",
            "dir.reader@atlasimmo.dz",
            null,
            "DirReader#2026",
            "ar",
            new[] { Role.SiteEngineerCode }));
        Assert.Equal(HttpStatusCode.Created, restrictedResp.StatusCode);
        var restrictedUser = await restrictedResp.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(restrictedUser);

        foreach (var assignedProject in new[] { created[0], created[3] })
        {
            var assignResp = await adminClient.PutAsJsonAsync(
                $"/api/projects/{assignedProject.Id}/members",
                new AssignProjectMemberRequest(restrictedUser!.Id, "SiteSupervisor", false, false, true, false));
            Assert.Equal(HttpStatusCode.OK, assignResp.StatusCode);
        }

        using var readerClient = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        await AttachCsrfTokenAsync(readerClient);
        await CompleteMandatoryPasswordChangeAsync(readerClient, "dir.reader", "DirReader#2026", "DirReaderPersonal#2026");

        var readerAll = await readerClient.GetFromJsonAsync<ProjectDirectoryPageDto>("/api/projects/directory?page=1&pageSize=25");
        Assert.NotNull(readerAll);
        Assert.Equal(2, readerAll!.TotalCount);
        Assert.Equal(new[] { created[3].Id, created[0].Id }, readerAll.Items.Select(p => p.Id).ToArray());

        // Search for unassigned project returns empty, never leaks existence.
        var readerUnassignedQuery = await readerClient.GetFromJsonAsync<ProjectDirectoryPageDto>(
            "/api/projects/directory?q=DIR-31-002");
        Assert.NotNull(readerUnassignedQuery);
        Assert.Equal(0, readerUnassignedQuery!.TotalCount);
        Assert.Empty(readerUnassignedQuery.Items);

        // Direct IDOR read on unassigned project returns 403.
        Assert.Equal(HttpStatusCode.Forbidden, (await readerClient.GetAsync($"/api/projects/{created[1].Id}")).StatusCode);
    }
}
