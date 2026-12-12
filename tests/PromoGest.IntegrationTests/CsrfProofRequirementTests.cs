using Microsoft.AspNetCore.Http;
using PromoGest.Api.Security;
using Xunit;

namespace PromoGest.IntegrationTests;

/// <summary>
/// Unit tests for the anti-forgery applicability boundary. They execute the exact predicate the
/// middleware uses, so a change to "when CSRF applies" cannot pass silently.
/// </summary>
public sealed class CsrfProofRequirementTests
{
    private static IRequestCookieCollection Cookies(params (string Name, string Value)[] cookies)
    {
        var collection = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (name, value) in cookies)
        {
            collection[name] = value;
        }

        return new RequestCookieCollection(collection);
    }

    private static IHeaderDictionary Headers(params (string Name, string Value)[] headers)
    {
        var dictionary = new HeaderDictionary();
        foreach (var (name, value) in headers)
        {
            dictionary[name] = value;
        }

        return dictionary;
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public void MutatingApiRequestWithAnyAmbientPromoGestCookieRequiresProof(string method)
    {
        foreach (var cookie in new[]
                 {
                     SessionCookieDefaults.CookieName,
                     SessionCookieDefaults.HostCookieName,
                     SessionCookieDefaults.CsrfCookieName,
                     CsrfProofRequirement.AntiforgeryCookieName
                 })
        {
            Assert.True(
                CsrfProofRequirement.IsRequired(method, "/api/auth/logout", Headers(), Cookies((cookie, "value"))),
                $"{method} carrying '{cookie}' must require anti-forgery proof");
        }
    }

    [Fact]
    public void RequestWithoutAnyPromoGestCookieDoesNotRequireProof()
    {
        // The first-run setup flow and cookie-less machine clients have no ambient credential
        // to be forged; the bootstrap-token/loopback guard is the authorization decision there.
        Assert.False(CsrfProofRequirement.IsRequired("POST", "/api/setup/initialize", Headers(), Cookies()));
    }

    [Fact]
    public void UnrelatedCookiesDoNotTriggerProof()
    {
        Assert.False(CsrfProofRequirement.IsRequired(
            "POST",
            "/api/setup/initialize",
            Headers(),
            Cookies(("theme", "dark"), ("locale", "ar"))));
    }

    [Fact]
    public void AuthorizationHeaderRequestsAreNotTreatedAsBrowserSessions()
    {
        Assert.False(CsrfProofRequirement.IsRequired(
            "POST",
            "/api/projects",
            Headers(("Authorization", "Bearer machine-token")),
            Cookies((SessionCookieDefaults.CookieName, "session"))));
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("HEAD")]
    [InlineData("OPTIONS")]
    public void SafeMethodsNeverRequireProof(string method)
    {
        Assert.False(CsrfProofRequirement.IsRequired(
            method,
            "/api/projects",
            Headers(),
            Cookies((SessionCookieDefaults.CookieName, "session"))));
    }

    [Fact]
    public void NonApiPathsNeverRequireProof()
    {
        Assert.False(CsrfProofRequirement.IsRequired(
            "POST",
            "/health/ready",
            Headers(),
            Cookies((SessionCookieDefaults.CookieName, "session"))));
    }

    [Fact]
    public void ApiPathMatchingIsSegmentAwareAndCaseInsensitive()
    {
        Assert.True(CsrfProofRequirement.IsRequired(
            "POST", "/API/projects", Headers(), Cookies((SessionCookieDefaults.CookieName, "session"))));
        Assert.False(CsrfProofRequirement.IsRequired(
            "POST", "/apixml", Headers(), Cookies((SessionCookieDefaults.CookieName, "session"))));
    }
}
