using Content.Application.Abstractions;

namespace Content.Application.Content.GetPosts;

// Shared cached read of all posts, ordered by PublishedAt descending (nulls last).
internal static class PostListReader
{
    public static Task<IReadOnlyList<PostListItemDto>> GetAllAsync(
        IContentRepository contentRepository,
        IContentReadCache readCache,
        CancellationToken ct)
    {
        return readCache.GetOrCreateAsync<IReadOnlyList<PostListItemDto>>(
            ContentReadCacheKeys.Posts,
            async token =>
            {
                var posts = await contentRepository.ListPostSummariesAsync(
                    ContentReadCacheKeys.BodyPreviewLength,
                    token);

                return posts
                    .Select(post => new PostListItemDto(
                        post.Id,
                        post.Title,
                        post.FeaturedImage,
                        post.Category,
                        post.PublishedAt,
                        ContentTextHelper.ToPlainTextExcerpt(post.BodyPreview)))
                    .ToArray();
            },
            ct);
    }
}
