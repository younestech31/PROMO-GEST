using Microsoft.AspNetCore.Http;

namespace PromoGest.Api.Security;

/// <summary>
/// Decides whether a request must present anti-forgery proof.
/// </summary>
/// <remarks>
/// The middleware applies the decision; keeping it as a pure function makes the security
/// boundary directly testable without standing up the whole HTTP pipeline.
/// </remarks>
public static class CsrfProofRequirement
{
    /// <summary>Cookie name ASP.NET Core uses for the anti-forgery token pair.</summary>
    public const string AntiforgeryCookieName = ".PromoGest.Antiforgery";

    /// <summary>
    /// True when the request mutates state under <c>/api</c> while carrying an ambient
    /// PromoGest cookie (session, CSRF or anti-forgery).
    /// </summary>
    public static bool IsRequired(string method, PathString path, IHeaderDictionary headers, IRequestCookieCollection cookies)
    {
        ArgumentNullException.ThrowIfNull(headers);
        ArgumentNullException.ThrowIfNull(cookies);

        if (!path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!IsStateChangingMethod(method))
        {
            return false;
        }

        if (headers.ContainsKey("Authorization"))
        {
            // A caller presenting its own credentials is not riding a browser session.
            return false;
        }

        return cookies.ContainsKey(SessionCookieDefaults.CookieName) ||
               cookies.ContainsKey(SessionCookieDefaults.HostCookieName) ||
               cookies.ContainsKey(SessionCookieDefaults.CsrfCookieName) ||
               cookies.ContainsKey(AntiforgeryCookieName);
    }

    public static bool IsStateChangingMethod(string method)
        => HttpMethods.IsPost(method) ||
           HttpMethods.IsPut(method) ||
           HttpMethods.IsPatch(method) ||
           HttpMethods.IsDelete(method);
}
