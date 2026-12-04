using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PromoGest.Contracts.Reference;
using Xunit;

namespace PromoGest.IntegrationTests;

public sealed partial class PostgresEndToEndTests
{
    [Fact]
    public async Task WithdrawnStagedReferenceInspection_IsNotServed_AndCanonicalWilayaCatalogueRemainsPublic()
    {
        var runtime = await _fixture.CreateIsolatedDatabaseConnectionStringAsync();
        var tempRoot = Path.Combine(Path.GetTempPath(), $"promogest_withdrawn_reference_{Guid.NewGuid():N}");
        using var factory = CreateFactory(runtime, tempRoot);
        using var anonymous = factory.CreateClient();

        var snapshotId = "sheets-sha256-" + new string('b', 64);
        foreach (var path in new[]
        {
            "/api/reference/staged",
            $"/api/reference/staged/{snapshotId}",
            $"/api/reference/staged/{snapshotId}/communes"
        })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync(path)).StatusCode);
        }

        var canonicalResponse = await anonymous.GetAsync("/api/reference/administrative-units");
        canonicalResponse.EnsureSuccessStatusCode();
        var canonical = (await canonicalResponse.Content.ReadFromJsonAsync<AdministrativeUnitsReferenceDto>())!;

        Assert.Equal(69, canonical.Wilayas.Count);
        Assert.Equal(0, canonical.CommunesCount);
        Assert.Equal("PendingOfficialVerification", canonical.CommuneDatasetStatus);

        await using var owner = ReferenceDb(_fixture.GetMigrationConnectionString(runtime));
        Assert.Equal(0, await owner.AdministrativeReferenceVersions.CountAsync());
    }
}
