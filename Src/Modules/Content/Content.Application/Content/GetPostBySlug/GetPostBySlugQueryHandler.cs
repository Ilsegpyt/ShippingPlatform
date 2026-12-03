using BuildingBlocks.Application;
using Content.Application.Abstractions;
using Content.Application.Content.GetContentById;
using Content.Application.Content.GetPosts;
using Content.Domain.Entities;
using MediatR;

namespace Content.Application.Content.GetPostBySlug;

public sealed class GetPostBySlugQueryHandler(
    IContentRepository contentRepository,
    IContentReadCache readCache)
    : IRequestHandler<GetPostBySlugQuery, Result<ContentDto>>
{
    public async Task<Result<ContentDto>> Handle(
        GetPostBySlugQuery query,
        CancellationToken ct)
    {
        var slug = query.Slug?.Trim().ToLowerInvariant();

        if (string.IsNullOrEmpty(slug))
            return Result.Failure<ContentDto>("Content not found.");

        var posts = await PostListReader.GetAllAsync(
            contentRepository,
            readCache,
            ct);

        // Titles are not unique; the most recently published match wins.
        var match = posts.FirstOrDefault(post =>
            ContentTextHelper.CreateSlug(post.Title) == slug);

        if (match is null)
            return Result.Failure<ContentDto>("Content not found.");

        var content = await contentRepository.GetByIdAsync(match.Id, ct);

        if (content is null || content.Type != ContentType.Post)
            return Result.Failure<ContentDto>("Content not found.");

        return Result.Success(new ContentDto(
            content.Id,
            content.ParentId,
            content.Title,
            content.Type,
            content.Body,
            content.FeaturedImage,
            content.LinkUrl,
            content.Category,
            content.PublishedAt,
            content.PageIntroText,
            content.PageContentOrder));
    }
}
