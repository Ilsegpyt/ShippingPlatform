
using Identity.Application.Abstractions;
using Identity.Application.Impersonation.EndImpersonation;
using Identity.Application.Impersonation.ImpersonateCustomer;
using Identity.Domain.ValueObjects;
using Identity.Infrastructure.Authorization;
using MediatR;
using System.Security.Claims;

namespace Api.Modules.Identity.Impersonation;

public static class ImpersonationEndpoints
{
    private const string RefreshTokenCookieName = "refreshToken";

    // Holds the staff member's own refresh token while "refreshToken" holds the impersonation one,
    // so ending impersonation can give the staff session back.
    public const string OriginalRefreshTokenCookieName = "originalRefreshToken";

    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost(
                "/api/identity/impersonation/customer",
                async (
                    ImpersonateCustomerRequest request,
                    HttpContext httpContext,
                    ClaimsPrincipal user,
                    ISender sender,
                    CancellationToken ct) =>
                {
                    var impersonatorUserId = user.GetUserId();

                    var command = new ImpersonateCustomerCommand(
                        impersonatorUserId,
                        request.CustomerUserId,
                        httpContext.Connection.RemoteIpAddress?.ToString(),
                        httpContext.Request.Headers.UserAgent.ToString(),
                        request.Reason);

                    var result = await sender.Send(command, ct);

                    if (result.IsFailure)
                        return Results.BadRequest(result.Error);

                    var originalRefreshToken = httpContext.Request.Cookies[RefreshTokenCookieName];

                    if (!string.IsNullOrWhiteSpace(originalRefreshToken))
                    {
                        SetCookie(httpContext, OriginalRefreshTokenCookieName, originalRefreshToken);
                    }

                    SetCookie(httpContext, RefreshTokenCookieName, result.Value.RefreshToken);

                    return Results.Ok(result.Value);
                })
            .RequirePermission(
                PermissionCatalog.CustomersImpersonate);

        app.MapPost(
                "/api/identity/impersonation/end",
                async (
                    EndImpersonationRequest request,
                    HttpContext httpContext,
                    ClaimsPrincipal user,
                    ISender sender,
                    ITokenService tokenService,
                    IIdentityUnitOfWork unitOfWork,
                    CancellationToken ct) =>
                {
                    var impersonatorUserId = user.GetUserId();

                    var command = new EndImpersonationCommand(
                        request.AuditLogId,
                        impersonatorUserId,
                        user.FindFirstValue("token_type") == "impersonation"
                            ? user.GetOrganizationId()
                            : null);

                    var result = await sender.Send(command, ct);

                    // Give the staff session back even when the audit log could not be closed
                    // (e.g. already ended), so the browser never stays stuck as the customer.
                    var impersonationRefreshToken = httpContext.Request.Cookies[RefreshTokenCookieName];

                    if (user.FindFirstValue("token_type") == "impersonation" &&
                        !string.IsNullOrWhiteSpace(impersonationRefreshToken))
                    {
                        await tokenService.RevokeAsync(impersonationRefreshToken, ct);
                        await unitOfWork.SaveChangesAsync(ct);
                    }

                    var originalRefreshToken = httpContext.Request.Cookies[OriginalRefreshTokenCookieName];

                    if (!string.IsNullOrWhiteSpace(originalRefreshToken))
                    {
                        SetCookie(httpContext, RefreshTokenCookieName, originalRefreshToken);
                    }
                    else if (user.FindFirstValue("token_type") == "impersonation")
                    {
                        // No staff session to return to: sign out instead of staying as the customer.
                        DeleteCookie(httpContext, RefreshTokenCookieName);
                    }

                    DeleteCookie(httpContext, OriginalRefreshTokenCookieName);

                    if (result.IsFailure)
                        return Results.BadRequest(result.Error);

                    return Results.Ok();
                })
            .RequireAuthorization();
    }

    private static CookieOptions CreateCookieOptions(HttpContext httpContext) => new()
    {
        HttpOnly = true,
        Secure = httpContext.Request.IsHttps ||
                 string.Equals(httpContext.Request.Headers["X-Forwarded-Proto"], "https", StringComparison.OrdinalIgnoreCase),
        SameSite = SameSiteMode.Lax,
        Path = "/"
    };

    private static void SetCookie(HttpContext httpContext, string name, string value)
    {
        var options = CreateCookieOptions(httpContext);
        options.Expires = DateTime.UtcNow.AddDays(14);

        httpContext.Response.Cookies.Append(name, value, options);
    }

    public static void DeleteCookie(HttpContext httpContext, string name)
    {
        httpContext.Response.Cookies.Delete(name, CreateCookieOptions(httpContext));
    }

    public sealed record ImpersonateCustomerRequest(
        Guid CustomerUserId,
        string? Reason);

    public sealed record EndImpersonationRequest(
        Guid? AuditLogId);
}
