using System.Diagnostics;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Idtp.Controller.Authentication;

public sealed class SessionAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    ISessionRepository sessionRepository,
    IClock clock) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Bearer";
    private const string BearerPrefix = "Bearer ";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(header) ||
            !header.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        var rawToken = header[BearerPrefix.Length..].Trim();
        if (string.IsNullOrEmpty(rawToken))
        {
            return AuthenticateResult.Fail("Bearer token is empty.");
        }

        var now = clock.UtcNow;
        var tokenHash = TokenHelper.HashToken(rawToken);
        var session = await sessionRepository.GetActiveWithUserByTokenHashAsync(
            tokenHash,
            now,
            Context.RequestAborted);

        if (session?.User is null || session.User.IsLockedOut(now))
        {
            return AuthenticateResult.Fail("Session is invalid, expired, or account is locked.");
        }

        var user = session.User;
        var effectivePermissions = user.GetEffectivePermissions();
        var claims = new List<Claim>(6 + effectivePermissions.Length)
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString("D")),
            new(AuthClaims.SessionId, session.Id.ToString("D")),
            new(AuthClaims.Audience, user.Audience.ToString()),
            new(AuthClaims.IsSuperAdmin, user.IsSuperAdmin ? "true" : "false")
        };

        if (user.Email is not null)
        {
            claims.Add(new Claim(ClaimTypes.Email, user.Email));
        }

        foreach (var permission in effectivePermissions)
        {
            claims.Add(new Claim(AuthClaims.Permission, permission));
        }

        if (user.AssignedRegionIds is { Length: > 0 })
        {
            foreach (var regionId in user.AssignedRegionIds)
            {
                claims.Add(new Claim(AuthClaims.RegionScope, regionId.ToString("D")));
            }
        }

        if (user.AssignedCategories is { Length: > 0 })
        {
            foreach (var category in user.AssignedCategories)
            {
                claims.Add(new Claim(AuthClaims.CategoryScope, category));
            }
        }

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        return AuthenticateResult.Success(ticket);
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        await WriteErrorAsync(
            StatusCodes.Status401Unauthorized,
            "Your session has expired or you are not signed in. Please sign in to continue.");
    }

    protected override async Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        await WriteErrorAsync(
            StatusCodes.Status403Forbidden,
            "You do not have permission to perform this action.");
    }

    private async Task WriteErrorAsync(int statusCode, string message)
    {
        if (Response.HasStarted)
        {
            return;
        }

        Response.StatusCode = statusCode;
        Response.ContentType = "application/json; charset=utf-8";
        await Response.WriteAsJsonAsync(Models.ApiResponse.Fail(message), Context.RequestAborted);
    }
}
