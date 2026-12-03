namespace Content.Application.Content;

internal static class ContentReadCacheKeys
{
    public const string Tree = "tree";
    public const string Posts = "posts";

    // Enough of the HTML body to produce a ~180 character plain-text excerpt.
    public const int BodyPreviewLength = 8000;
}
