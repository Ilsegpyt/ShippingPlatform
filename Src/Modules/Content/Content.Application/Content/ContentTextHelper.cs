using System.Net;
using System.Text.RegularExpressions;

namespace Content.Application.Content;

public static partial class ContentTextHelper
{
    public const int DefaultExcerptLength = 180;

    // Converts HTML into a short plain-text excerpt. Returns "" when there is no text.
    public static string ToPlainTextExcerpt(
        string? html,
        int maxLength = DefaultExcerptLength)
    {
        if (string.IsNullOrWhiteSpace(html))
            return string.Empty;

        string text;

        try
        {
            text = ScriptOrStyleRegex().Replace(html, " ");
            text = TagRegex().Replace(text, " ");
            // The body preview may end in the middle of a tag or entity.
            text = TrailingPartialTagRegex().Replace(text, " ");
            text = TrailingPartialEntityRegex().Replace(text, " ");
            text = WebUtility.HtmlDecode(text);
            text = WhitespaceRegex().Replace(text, " ").Trim();
        }
        catch (RegexMatchTimeoutException)
        {
            return string.Empty;
        }

        if (text.Length <= maxLength)
            return text;

        var cut = maxLength;

        // Never split a surrogate pair.
        if (char.IsHighSurrogate(text[cut - 1]))
            cut--;

        return $"{text[..cut].TrimEnd()}...";
    }

    // Mirrors createSlug() in the frontend NewsDetails page for legacy title links.
    public static string CreateSlug(string? title)
    {
        if (string.IsNullOrEmpty(title))
            return string.Empty;

        var slug = title.ToLowerInvariant().Trim().Replace("&", "and");
        slug = NonSlugCharRegex().Replace(slug, string.Empty);
        slug = WhitespaceRegex().Replace(slug, "-");
        slug = RepeatedDashRegex().Replace(slug, "-");

        return slug;
    }

    [GeneratedRegex(@"<(script|style)\b[^>]*>.*?</\1\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline, 1000)]
    private static partial Regex ScriptOrStyleRegex();

    [GeneratedRegex(@"<[^>]*>", RegexOptions.None, 1000)]
    private static partial Regex TagRegex();

    [GeneratedRegex(@"<[^>]*$", RegexOptions.None, 1000)]
    private static partial Regex TrailingPartialTagRegex();

    [GeneratedRegex(@"&[#a-zA-Z0-9]*$", RegexOptions.None, 1000)]
    private static partial Regex TrailingPartialEntityRegex();

    [GeneratedRegex(@"\s+", RegexOptions.None, 1000)]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"[^a-z0-9\s-]", RegexOptions.None, 1000)]
    private static partial Regex NonSlugCharRegex();

    [GeneratedRegex(@"-+", RegexOptions.None, 1000)]
    private static partial Regex RepeatedDashRegex();
}
