using System.Text.Json;
using System.Text.RegularExpressions;

namespace Content.Application.Content;

public static class ContentImageHelper
{
    // Extracts local image URLs from the featured image and HTML body.
    public static HashSet<string> ExtractLocalImageUrls(
        string? featuredImage,
        string? body,
        string? pageContentOrder = null)
    {
        var imageUrls = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        // Include the featured image if it belongs to our uploads folder.
        AddLocalImageUrl(imageUrls, featuredImage);

        // TipTap stores <img> markup in HTML strings. When this HTML is
        // serialized inside PageContentOrder JSON, quotes are escaped; scan
        // decoded JSON string values rather than the raw JSON representation.
        ExtractHtmlImages(imageUrls, body);
        if (!string.IsNullOrWhiteSpace(pageContentOrder))
        {
            try
            {
                using var document = JsonDocument.Parse(pageContentOrder);
                VisitJson(document.RootElement, imageUrls);
            }
            catch (JsonException)
            {
                // Preserve legacy support for content that is plain HTML.
                ExtractHtmlImages(imageUrls, pageContentOrder);
            }
        }

        return imageUrls;
    }

    private static void VisitJson(JsonElement element, HashSet<string> urls)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject()) VisitJson(property.Value, urls);
                break;
            case JsonValueKind.Array:
                foreach (var child in element.EnumerateArray()) VisitJson(child, urls);
                break;
            case JsonValueKind.String:
                ExtractHtmlImages(urls, element.GetString());
                break;
        }
    }

    private static void ExtractHtmlImages(HashSet<string> urls, string? html)
    {
        if (string.IsNullOrWhiteSpace(html)) return;
        var matches = Regex.Matches(html, """src\s*=\s*["']([^"']+)["']""", RegexOptions.IgnoreCase);
        foreach (Match match in matches) AddLocalImageUrl(urls, match.Groups[1].Value);
    }

    // Accepts only images stored directly inside /uploads/content/.
    private static void AddLocalImageUrl(
        HashSet<string> imageUrls,
        string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
            return;

        var value = imageUrl.Trim();

        // Convert absolute URLs into paths.
        if (Uri.TryCreate(value, UriKind.Absolute, out var uri))
        {
            value = uri.AbsolutePath;
        }

        // Remove query strings.
        var queryIndex = value.IndexOf('?');

        if (queryIndex >= 0)
            value = value[..queryIndex];

        value = Uri.UnescapeDataString(value)
            .Replace('\\', '/');

        const string allowedPrefix = "/uploads/content/";

        // Ignore external images and paths outside our uploads folder.
        if (!value.StartsWith(
                allowedPrefix,
                StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        // Reject nested paths and invalid file names.
        var fileName = value[allowedPrefix.Length..];

        if (string.IsNullOrWhiteSpace(fileName)
            || fileName.Contains('/')
            || fileName is "." or "..")
        {
            return;
        }

        imageUrls.Add(allowedPrefix + fileName);
    }
}