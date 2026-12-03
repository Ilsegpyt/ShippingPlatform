using BuildingBlocks.Application;
using Content.Domain.Entities;
using MediatR;

namespace Content.Application.Content.GetContentTree;

public sealed record GetContentTreeQuery
    : IRequest<Result<IReadOnlyList<ContentTreeNodeDto>>>;

// Lightweight node for public navigation, routing and hero resolution.
// Excerpt is a plain-text summary of Body ("" when there is none).
public sealed record ContentTreeNodeDto(
    Guid Id,
    Guid? ParentId,
    string Title,
    ContentType Type,
    string? FeaturedImage,
    string? LinkUrl,
    string? Category,
    DateTime? PublishedAt,
    string Excerpt);
