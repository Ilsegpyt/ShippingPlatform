using Content.Domain.Entities;

namespace Content.Application.Abstractions;

// Lightweight projection of a Content row. BodyPreview is a bounded prefix of
// Body used only to build plain-text excerpts; the full Body is never loaded.
public sealed record ContentSummary(
    Guid Id,
    Guid? ParentId,
    string Title,
    ContentType Type,
    string? FeaturedImage,
    string? LinkUrl,
    string? Category,
    DateTime? PublishedAt,
    string? BodyPreview);
