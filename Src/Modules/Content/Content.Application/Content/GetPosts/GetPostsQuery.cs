using BuildingBlocks.Application;
using MediatR;

namespace Content.Application.Content.GetPosts;

public sealed record GetPostsQuery(
    string? Category,
    int? Page,
    int? PageSize
) : IRequest<Result<PagedResult<PostListItemDto>>>;

public sealed record PostListItemDto(
    Guid Id,
    string Title,
    string? FeaturedImage,
    string? Category,
    DateTime? PublishedAt,
    string Excerpt);
