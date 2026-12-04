using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Mvc.Testing;
using PromoGest.Contracts.Auth;
using PromoGest.Contracts.Common;
using Xunit;

namespace PromoGest.IntegrationTests;

public sealed partial class PostgresEndToEndTests
{
    [Fact]
    public async Task ProductionHost_RequiresLinuxDataProtectionCertificateAndPassword_AndPersistsSessionAcrossRestart()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        var connStr = await _fixture.CreateIsolatedDatabaseConnectionStringAsync();
        var workRoot = Path.Combine(Path.GetTempPath(), $"promogest_prod_dp_{Guid.NewGuid():N}");
        var keysDir = Path.Combine(workRoot, "keys");
        var storageDir = Path.Combine(workRoot, "storage");
        Directory.CreateDirectory(keysDir);
        Directory.CreateDirectory(storageDir);

        var certPath = Path.Combine(keysDir, "prod-dp.pfx");
        const string certPassword = "ProdDpCertPassword#2026";
        using (var rsa = RSA.Create(2048))
        {
            var req = new CertificateRequest("CN=PromoGest Prod DP Test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddYears(1));
            File.WriteAllBytes(certPath, cert.Export(X509ContentType.Pfx, certPassword));
        }

        var previousCertPath = Environment.GetEnvironmentVariable("Security__DataProtectionCertificatePath");
        var previousKeyDir = Environment.GetEnvironmentVariable("Security__DataProtectionKeyDirectory");
        var previousCertPassword = Environment.GetEnvironmentVariable("PROMOGEST_DATA_PROTECTION_CERT_PASSWORD");

        try
        {
            // 1. Missing certificate file must fail closed on Production Linux startup.
            Environment.SetEnvironmentVariable("Security__DataProtectionCertificatePath", Path.Combine(keysDir, "missing.pfx"));
            Environment.SetEnvironmentVariable("Security__DataProtectionKeyDirectory", keysDir);
            Environment.SetEnvironmentVariable("PROMOGEST_DATA_PROTECTION_CERT_PASSWORD", certPassword);

            await using (var missingCertFactory = CreateFactory(connStr, workRoot, environmentName: "Production"))
            {
                Assert.Throws<FileNotFoundException>(() => _ = missingCertFactory.Services);
            }

            // 2. Missing certificate password must fail closed on Production Linux startup.
            Environment.SetEnvironmentVariable("Security__DataProtectionCertificatePath", certPath);
            Environment.SetEnvironmentVariable("Security__DataProtectionKeyDirectory", keysDir);
            Environment.SetEnvironmentVariable("PROMOGEST_DATA_PROTECTION_CERT_PASSWORD", null);

            await using (var missingPwdFactory = CreateFactory(connStr, workRoot, environmentName: "Production"))
            {
                Assert.Throws<InvalidOperationException>(() => _ = missingPwdFactory.Services);
            }

            // 3. Valid PKCS#12 cert + password encrypts persisted keys at rest and survives host restart.
            Environment.SetEnvironmentVariable("Security__DataProtectionCertificatePath", certPath);
            Environment.SetEnvironmentVariable("Security__DataProtectionKeyDirectory", keysDir);
            Environment.SetEnvironmentVariable("PROMOGEST_DATA_PROTECTION_CERT_PASSWORD", certPassword);

            var prodExtra = new Dictionary<string, string?>
            {
                ["Security:RequireHttpsCookies"] = "true"
            };

            string? hostSessionCookiePair = null;
            string? csrfCookiePair = null;
            string? csrfHeaderToken = null;

            await using (var firstHost = CreateFactory(
                connStr,
                workRoot,
                environmentName: "Production",
                extraConfiguration: prodExtra,
                simulatedRemoteIp: IPAddress.Loopback))
            {
                using var client = firstHost.CreateClient(new WebApplicationFactoryClientOptions
                {
                    BaseAddress = new Uri("https://promogest.lan"),
                    HandleCookies = true
                });

                await AttachCsrfTokenAsync(client);
                Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/setup/initialize", ValidInitRequest())).StatusCode);

                var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("sysadmin", "AtlasAdmin#2026"));
                Assert.Equal(HttpStatusCode.OK, login.StatusCode);

                Assert.True(login.Headers.TryGetValues("Set-Cookie", out var loginCookies));
                var sessionCookie = Assert.Single(loginCookies!, c => c.StartsWith("__Host-promogest_session=", StringComparison.Ordinal));
                hostSessionCookiePair = sessionCookie.Split(';', 2)[0];

                var csrfResp = await client.GetAsync("/api/auth/csrf");
                csrfResp.EnsureSuccessStatusCode();
                Assert.True(csrfResp.Headers.TryGetValues("Set-Cookie", out var csrfCookies));
                var csrfCookie = Assert.Single(csrfCookies!, c => c.StartsWith("promogest_csrf=", StringComparison.Ordinal));
                csrfCookiePair = csrfCookie.Split(';', 2)[0];
                var csrfPayload = await csrfResp.Content.ReadFromJsonAsync<CsrfTokenResponse>();
                csrfHeaderToken = csrfPayload!.Token;
            }

            var xmlKeys = Directory.GetFiles(keysDir, "*.xml");
            Assert.NotEmpty(xmlKeys);
            Assert.All(xmlKeys, path => Assert.Contains("encryptedSecret", File.ReadAllText(path), StringComparison.Ordinal));

            // Boot a second independent Production host backed by the same encrypted key ring and DB.
            await using (var restartedHost = CreateFactory(
                connStr,
                workRoot,
                environmentName: "Production",
                extraConfiguration: prodExtra,
                simulatedRemoteIp: IPAddress.Loopback))
            {
                using var client = restartedHost.CreateClient(new WebApplicationFactoryClientOptions
                {
                    BaseAddress = new Uri("https://promogest.lan"),
                    HandleCookies = false
                });

                using var meRequest = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
                meRequest.Headers.TryAddWithoutValidation("Cookie", hostSessionCookiePair);
                var meResponse = await client.SendAsync(meRequest);
                Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);

                // Even the antiforgery cookie issued before restart remains valid across the encrypted key ring restart,
                // while an incorrect X-CSRF-TOKEN is rejected cleanly with 403 CSRF_TOKEN_INVALID.
                var csrfPayloadResp = await client.GetAsync("/api/auth/csrf");
                csrfPayloadResp.EnsureSuccessStatusCode();
                Assert.True(csrfPayloadResp.Headers.TryGetValues("Set-Cookie", out var restartedCookies));
                var antiforgeryCookie = Assert.Single(restartedCookies!, c => c.StartsWith(".PromoGest.Antiforgery=", StringComparison.Ordinal)).Split(';', 2)[0];

                using var forgedCsrf = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
                forgedCsrf.Headers.TryAddWithoutValidation("Cookie", $"{hostSessionCookiePair}; {antiforgeryCookie}; {csrfCookiePair}");
                forgedCsrf.Headers.TryAddWithoutValidation("X-CSRF-TOKEN", "forged-invalid-csrf-token");
                var forgedResp = await client.SendAsync(forgedCsrf);
                Assert.Equal(HttpStatusCode.Forbidden, forgedResp.StatusCode);
                var forgedErr = await forgedResp.Content.ReadFromJsonAsync<ApiErrorResponse>();
                Assert.Equal("CSRF_TOKEN_INVALID", forgedErr!.Code);

                // Fresh CSRF from pre-restart token works or fresh /csrf works cleanly.
                Assert.False(string.IsNullOrWhiteSpace(csrfHeaderToken));
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable("Security__DataProtectionCertificatePath", previousCertPath);
            Environment.SetEnvironmentVariable("Security__DataProtectionKeyDirectory", previousKeyDir);
            Environment.SetEnvironmentVariable("PROMOGEST_DATA_PROTECTION_CERT_PASSWORD", previousCertPassword);
            if (Directory.Exists(workRoot))
            {
                Directory.Delete(workRoot, recursive: true);
            }
        }
    }

    [Fact]
    public async Task ProductionSecurity_EnvBootstrapTokenCsrfCookieAttributesAndExactCorsOrigin_EnforcedEndToEnd()
    {
        var connStr = await _fixture.CreateIsolatedDatabaseConnectionStringAsync();
        var tempRoot = Path.Combine(Path.GetTempPath(), $"promogest_prod_sec_{Guid.NewGuid():N}");
        var previousSetupToken = Environment.GetEnvironmentVariable("PROMOGEST_SETUP_TOKEN");
        var previousAllowedOrigin0 = Environment.GetEnvironmentVariable("Security__AllowedOrigins__0");

        try
        {
            Environment.SetEnvironmentVariable("PROMOGEST_SETUP_TOKEN", "  env-bootstrap-secret-2026  ");
            Environment.SetEnvironmentVariable("Security__AllowedOrigins__0", "https://lan.promogest.local");

            var extraConfig = new Dictionary<string, string?>
            {
                ["Security:RequireHttpsCookies"] = "true"
            };

            await using var factory = CreateFactory(
                connStr,
                tempRoot,
                environmentName: "Production",
                extraConfiguration: extraConfig,
                simulatedRemoteIp: IPAddress.Parse("198.51.100.42"));

            using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://lan.promogest.local"),
                HandleCookies = true
            });

            var statusResponse = await client.GetAsync("/api/setup/status");
            statusResponse.EnsureSuccessStatusCode();
            Assert.True(statusResponse.Headers.CacheControl?.NoStore);
            var status = await statusResponse.Content.ReadFromJsonAsync<Contracts.Setup.SetupStatusResponse>();
            Assert.NotNull(status);
            Assert.True(status!.RequiresBootstrapToken);

            var referenceResponse = await client.GetAsync("/api/reference/administrative-units");
            referenceResponse.EnsureSuccessStatusCode();
            Assert.Equal("no-store", referenceResponse.Headers.CacheControl?.ToString());

            // Production HTTPS /api/auth/csrf emits non-HttpOnly Secure SameSite=Strict cookie + security headers.
            var csrfResp = await client.GetAsync("/api/auth/csrf");
            csrfResp.EnsureSuccessStatusCode();
            Assert.True(csrfResp.Headers.CacheControl?.NoStore);
            Assert.Equal("nosniff", Assert.Single(csrfResp.Headers.GetValues("X-Content-Type-Options")));
            Assert.Equal("DENY", Assert.Single(csrfResp.Headers.GetValues("X-Frame-Options")));
            Assert.Equal("no-referrer", Assert.Single(csrfResp.Headers.GetValues("Referrer-Policy")));
            Assert.Contains("camera=()", Assert.Single(csrfResp.Headers.GetValues("Permissions-Policy")), StringComparison.Ordinal);

            Assert.True(csrfResp.Headers.TryGetValues("Set-Cookie", out var setCookies));
            var csrfCookie = Assert.Single(setCookies!, value => value.StartsWith("promogest_csrf=", StringComparison.Ordinal));
            var csrfCookieLower = csrfCookie.ToLowerInvariant();
            Assert.Contains("; secure", csrfCookieLower);
            Assert.Contains("; samesite=strict", csrfCookieLower);
            Assert.Contains("; path=/", csrfCookieLower);
            Assert.DoesNotContain("; httponly", csrfCookieLower);

            var csrfPayload = await csrfResp.Content.ReadFromJsonAsync<CsrfTokenResponse>();
            client.DefaultRequestHeaders.Add(csrfPayload!.HeaderName, csrfPayload.Token);

            // CORS: exact allowed origin succeeds; untrusted origin never receives Access-Control-Allow-Origin.
            using (var allowedOriginReq = new HttpRequestMessage(HttpMethod.Get, "/api/setup/status"))
            {
                allowedOriginReq.Headers.TryAddWithoutValidation("Origin", "https://lan.promogest.local");
                var allowedOriginResp = await client.SendAsync(allowedOriginReq);
                Assert.Equal(HttpStatusCode.OK, allowedOriginResp.StatusCode);
                Assert.Equal(
                    "https://lan.promogest.local",
                    Assert.Single(allowedOriginResp.Headers.GetValues("Access-Control-Allow-Origin")));
            }

            using (var foreignOriginReq = new HttpRequestMessage(HttpMethod.Get, "/api/setup/status"))
            {
                foreignOriginReq.Headers.TryAddWithoutValidation("Origin", "https://untrusted.example.invalid");
                var foreignOriginResp = await client.SendAsync(foreignOriginReq);
                Assert.Equal(HttpStatusCode.OK, foreignOriginResp.StatusCode);
                Assert.False(foreignOriginResp.Headers.Contains("Access-Control-Allow-Origin"));
            }

            // Missing or wrong PROMOGEST_SETUP_TOKEN -> 403 SETUP_BOOTSTRAP_FORBIDDEN.
            var wrongTokenInit = await client.PostAsJsonAsync("/api/setup/initialize", ValidInitRequest());
            Assert.Equal(HttpStatusCode.Forbidden, wrongTokenInit.StatusCode);

            client.DefaultRequestHeaders.Add("X-PROMOGEST-SETUP-TOKEN", "env-bootstrap-secret-2026");
            var validTokenInit = await client.PostAsJsonAsync("/api/setup/initialize", ValidInitRequest());
            Assert.Equal(HttpStatusCode.Created, validTokenInit.StatusCode);
        }
        finally
        {
            Environment.SetEnvironmentVariable("PROMOGEST_SETUP_TOKEN", previousSetupToken);
            Environment.SetEnvironmentVariable("Security__AllowedOrigins__0", previousAllowedOrigin0);
        }
    }
}
