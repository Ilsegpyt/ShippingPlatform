using BuildingBlocks.Application;
using Content.Application.Content.GetContentById;
using MediatR;

namespace Content.Application.Content.GetPostBySlug;

// Resolves legacy title-based news links (/news/{slug}) to the full Post.
public sealed record GetPostBySlugQuery(
    string Slug
) : IRequest<Result<ContentDto>>;
