using Content.Application.Content.GetPosts;
using MediatR;

namespace Api.Modules.Content.GetPosts;

public static class GetPostsEndpoint
{
    // Public (no RequirePermission): the website reads it anonymously, and the
    // frontend redirects any 403 to /login.
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/content/posts",
            async (
                string? category,
                int? page,
                int? pageSize,
                ISender sender,
                CancellationToken ct) =>
            {
                var query = new GetPostsQuery(category, page, pageSize);

                var result = await sender.Send(query, ct);

                return result.IsSuccess
                    ? Results.Ok(result.Value)
                    : Results.BadRequest(result.Error);
            });
    }
}
