using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using PromoGest.Api.Controllers;
using PromoGest.Api.Security;
using Xunit;

namespace PromoGest.IntegrationTests;

public sealed class HttpSecurityDefaultsTests
{
    [Fact]
    public void KestrelLimits_AreExplicitAndDocumentUploadKeepsItsNarrowerLimit()
    {
        var options = new KestrelServerOptions();
        HttpSecurityDefaults.ConfigureKestrel(options);

        Assert.Equal((long?)30_000_000, options.Limits.MaxRequestBodySize);
        Assert.Equal(TimeSpan.FromSeconds(15), options.Limits.RequestHeadersTimeout);
        Assert.Equal(TimeSpan.FromMinutes(2), options.Limits.KeepAliveTimeout);

        var uploadMethod = typeof(ProjectDocumentsController).GetMethod(nameof(ProjectDocumentsController.Upload));
        Assert.NotNull(uploadMethod);
        var requestLimit = Assert.Single(uploadMethod!.GetCustomAttributes(typeof(RequestSizeLimitAttribute), inherit: true));
        Assert.Equal(26L * 1024 * 1024, Assert.IsAssignableFrom<IRequestSizeLimitMetadata>(requestLimit).MaxRequestBodySize);
        Assert.True(options.Limits.MaxRequestBodySize > 26L * 1024 * 1024);
    }

    [Fact]
    public void HstsPolicy_UsesShortInitialLifetimeWithoutSubdomainOrPreloadExpansion()
    {
        var options = new HstsOptions();
        HttpSecurityDefaults.ConfigureHsts(options);

        Assert.Equal(TimeSpan.FromDays(1), options.MaxAge);
        Assert.False(options.IncludeSubDomains);
        Assert.False(options.Preload);
    }

    [Theory]
    [InlineData(413, "PAYLOAD_TOO_LARGE")]
    [InlineData(400, "BAD_HTTP_REQUEST")]
    public async Task ExceptionHandlingMiddleware_MapsBadHttpRequestStatusCodesWithoutMaskingAs500(
        int expectedStatusCode,
        string expectedErrorCode)
    {
        var context = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        context.Request.Method = "POST";
        context.Request.Path = "/api/projects";

        var middleware = new PromoGest.Api.Middleware.ExceptionHandlingMiddleware(
            _ => throw new Microsoft.AspNetCore.Http.BadHttpRequestException(
                "Simulated Kestrel request limit violation.",
                expectedStatusCode),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<PromoGest.Api.Middleware.ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(expectedStatusCode, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        var error = await System.Text.Json.JsonSerializer.DeserializeAsync<PromoGest.Contracts.Common.ApiErrorResponse>(
            context.Response.Body,
            new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        Assert.NotNull(error);
        Assert.Equal(expectedErrorCode, error!.Code);
    }

    [Fact]
    public async Task LiveKestrel_RejectsChunkedOversizedBodyWithStructured413()
    {
        var builder = Microsoft.AspNetCore.Builder.WebApplication.CreateBuilder();
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.Listen(System.Net.IPAddress.Loopback, 0);
            options.Limits.MaxRequestBodySize = 1024;
        });

        await using var app = builder.Build();
        app.UseMiddleware<PromoGest.Api.Middleware.ExceptionHandlingMiddleware>();
        app.MapPost("/payload", async (Microsoft.AspNetCore.Http.HttpContext context) =>
        {
            await context.Request.Body.CopyToAsync(Stream.Null);
            return Microsoft.AspNetCore.Http.Results.Ok();
        });

        await app.StartAsync();

        var server = app.Services.GetRequiredService<Microsoft.AspNetCore.Hosting.Server.IServer>();
        var addresses = server.Features
            .Get<Microsoft.AspNetCore.Hosting.Server.Features.IServerAddressesFeature>();
        Assert.NotNull(addresses);
        var address = Assert.Single(addresses!.Addresses);

        using var client = new HttpClient
        {
            DefaultRequestVersion = System.Net.HttpVersion.Version11,
            DefaultVersionPolicy = HttpVersionPolicy.RequestVersionExact
        };
        // Chunked transfer forces Kestrel to enforce the configured limit while the body is streamed.
        using var content = new ChunkedPayloadContent(new byte[1025]);
        using var response = await client.PostAsync(new Uri(new Uri(address), "/payload"), content);

        Assert.Equal(System.Net.HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<PromoGest.Contracts.Common.ApiErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("PAYLOAD_TOO_LARGE", error!.Code);
    }

    private sealed class ChunkedPayloadContent(byte[] payload) : HttpContent
    {
        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }

        protected override Task SerializeToStreamAsync(Stream stream, System.Net.TransportContext? context)
            => stream.WriteAsync(payload, 0, payload.Length);
    }

}
