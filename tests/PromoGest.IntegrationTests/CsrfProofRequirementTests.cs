using System.Collections;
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
        var builder = new RequestCookieCollectionBuilder();
        foreach (var (name, value) in cookies)
        {
            builder[name] = value;
        }

        return builder.Build();
    }

    /// <summary>
    /// Minimal stand-in for the framework's internal cookie collection. The production code
    /// only calls <see cref="IRequestCookieCollection.ContainsKey"/> and enumerates the keys,
    /// so a test double keeps the boundary unit-testable without an HTTP pipeline.
    /// </summary>
    private sealed class RequestCookieCollectionBuilder
    {
        private readonly Dictionary<string, string> _cookies = new(StringComparer.Ordinal);

        public string this[string name]
        {
            set => _cookies[name] = value;
        }

        public IRequestCookieCollection Build() => new Collection(_cookies);

        private sealed class Collection(Dictionary<string, string> cookies) : IRequestCookieCollection
        {
            public string? this[string key] =>
                cookies.TryGetValue(key, out var value) ? value : null;

            public int Count => cookies.Count;

            public ICollection<string> Keys => cookies.Keys;

            public bool ContainsKey(string key) => cookies.ContainsKey(key);

            public bool TryGetValue(string key, out string value) =>
                cookies.TryGetValue(key, out value!);

            public IEnumerator<KeyValuePair<string, string>> GetEnumerator() => cookies.GetEnumerator();

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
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
