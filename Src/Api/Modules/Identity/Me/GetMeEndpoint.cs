using Identity.Application.Me.GetMe;
using Identity.Infrastructure.Authorization;
using MediatR;
using System.Security.Claims;

namespace Api.Modules.Identity.Me;

public static class GetMeEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/me", async (
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken ct) =>
        {
            var userId = user.GetUserId();

            Guid? impersonatedCustomerId =
                user.FindFirstValue("token_type") == "impersonation"
                    ? user.GetOrganizationId()
                    : null;

            var result = await sender.Send(
                new GetMeQuery(userId, impersonatedCustomerId),
                ct);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.BadRequest(result.Error);
        }).RequireAuthorization();
    }
}