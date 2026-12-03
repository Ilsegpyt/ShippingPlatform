using BuildingBlocks.Application;
using Content.Application.Abstractions;
using MediatR;

namespace Content.Application.Content.GetPosts;

public sealed class GetPostsQueryHandler(
    IContentRepository contentRepository,
    IContentReadCache readCache)
    : IRequestHandler<GetPostsQuery, Result<PagedResult<PostListItemDto>>>
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;

    public async Task<Result<PagedResult<PostListItemDto>>> Handle(
        GetPostsQuery query,
        CancellationToken ct)
    {
        var posts = await PostListReader.GetAllAsync(
            contentRepository,
            readCache,
            ct);

        IEnumerable<PostListItemDto> filtered = posts;

        var category = query.Category?.Trim();

        if (!string.IsNullOrEmpty(category))
        {
            filtered = filtered.Where(post =>
                string.Equals(
                    post.Category?.Trim(),
                    category,
                    StringComparison.OrdinalIgnoreCase));
        }

        var matching = filtered.ToList();

        var pageNumber = query.Page is > 0 ? query.Page.Value : 1;
        var pageSize = query.PageSize is > 0
            ? Math.Min(query.PageSize.Value, MaxPageSize)
            : DefaultPageSize;

        var skip = (long)(pageNumber - 1) * pageSize;

        var items = skip >= matching.Count
            ? []
            : matching.Skip((int)skip).Take(pageSize).ToList();

        return Result.Success(new PagedResult<PostListItemDto>(
            items,
            matching.Count,
            pageNumber,
            pageSize));
    }
}
