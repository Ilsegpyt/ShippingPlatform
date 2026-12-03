using Content.Application.Content.GetPostBySlug;
using MediatR;

namespace Api.Modules.Content.GetPostBySlug;

public static class GetPostBySlugEndpoint
{
    // Public (no RequirePermission): resolves legacy title-based /news/{slug} links.
    // The literal "posts/by-slug" segments cannot collide with /api/content/{id:guid}.
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/content/posts/by-slug/{slug}",
            async (
                string slug,
                ISender sender,
                CancellationToken ct) =>
            {
                var result = await sender.Send(new GetPostBySlugQuery(slug), ct);

                return result.IsSuccess
                    ? Results.Ok(result.Value)
                    : Results.NotFound(result.Error);
            });
    }
}
