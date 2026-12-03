using BuildingBlocks.Application;
using Content.Application.Abstractions;
using MediatR;

namespace Content.Application.Content.GetContentTree;

public sealed class GetContentTreeQueryHandler(
    IContentRepository contentRepository,
    IContentReadCache readCache)
    : IRequestHandler<
        GetContentTreeQuery,
        Result<IReadOnlyList<ContentTreeNodeDto>>>
{
    public async Task<Result<IReadOnlyList<ContentTreeNodeDto>>> Handle(
        GetContentTreeQuery query,
        CancellationToken ct)
    {
        var nodes = await readCache.GetOrCreateAsync<IReadOnlyList<ContentTreeNodeDto>>(
            ContentReadCacheKeys.Tree,
            async token =>
            {
                var items = await contentRepository.ListSummariesAsync(
                    ContentReadCacheKeys.BodyPreviewLength,
                    token);

                return items
                    .Select(item => new ContentTreeNodeDto(
                        item.Id,
                        item.ParentId,
                        item.Title,
                        item.Type,
                        item.FeaturedImage,
                        item.LinkUrl,
                        item.Category,
                        item.PublishedAt,
                        ContentTextHelper.ToPlainTextExcerpt(item.BodyPreview)))
                    .ToArray();
            },
            ct);

        return Result.Success(nodes);
    }
}
