using Content.Application.Content.GetContentTree;
using MediatR;

namespace Api.Modules.Content.GetContentTree;

public static class GetContentTreeEndpoint
{
    // Public (no RequirePermission): the website reads it anonymously, and the
    // frontend redirects any 403 to /login.
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/content/tree",
            async (
                ISender sender,
                CancellationToken ct) =>
            {
                var result = await sender.Send(new GetContentTreeQuery(), ct);

                return result.IsSuccess
                    ? Results.Ok(result.Value)
                    : Results.BadRequest(result.Error);
            });
    }
}
