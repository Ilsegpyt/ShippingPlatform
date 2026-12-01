using System.Text.Json;

namespace Content.Application.Content;

// One validation entry point shared by Create and Update. V1 rules remain unchanged.
internal static class PageContentOrderValidator
{
    private static readonly JsonDocumentOptions JsonOptions = new() { MaxDepth = 32 };

    public static bool IsValid(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return false;
        try
        {
            using var document = JsonDocument.Parse(json, JsonOptions);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("version", out var version) ||
                !version.TryGetInt32(out var number)) return false;
            return number switch
            {
                1 => HasValidV1Structure(json),
                2 => HasValidV2Structure(root),
                _ => false
            };
        }
        catch (JsonException) { return false; }
        catch (InvalidOperationException) { return false; }
    }

    // V2: pre-defined layouts, 1–4 cards and independently ordered rich-text blocks.
    // Images are embedded as <img src="..."> HTML by the existing TipTap uploader.
    private static bool HasValidV2Structure(JsonElement root)
    {
        if (!root.TryGetProperty("sections", out var sections) ||
            sections.ValueKind != JsonValueKind.Array ||
            sections.GetArrayLength() is < 1 or > 100) return false;

        var ids = new HashSet<string>(StringComparer.Ordinal);

        // Optional Page-level highlights/closings, before or after all sections.
        if (root.TryGetProperty("blocks", out var pageBlocks) &&
            !HasValidBlocks(pageBlocks, ids, allowRichText: false)) return false;


        foreach (var section in sections.EnumerateArray())
        {
            if (section.ValueKind != JsonValueKind.Object || !HasUniqueId(section, ids) ||
                !section.TryGetProperty("layout", out var layout) || layout.ValueKind != JsonValueKind.String ||
                !section.TryGetProperty("cards", out var cards) || cards.ValueKind != JsonValueKind.Array) return false;


var layoutName = layout.GetString();

var count = layoutName switch
{
    // 1 Card
    "single" => 1,

    // 2 Cards
    "two-columns" or
    "two-rows" => 2,

    // 3 Cards
    "three-columns" or
    "three-rows" or
    "one-left-two-right" or
    "one-right-two-left" or
    "one-top-two-bottom" or
    "two-top-one-bottom" => 3,

    // 4 Cards
    "four-columns" or
    "four-rows" or
    "two-by-two" or
    "three-left-one-right" or
    "one-left-three-right" or
    "one-top-three-bottom" or
    "three-top-one-bottom" => 4,

    _ => 0
};

            if (count == 0 || cards.GetArrayLength() != count) return false;
                        // Optional section-level highlights and closings.
            if (section.TryGetProperty("blocks", out var sectionBlocks) &&
                !HasValidBlocks(sectionBlocks, ids, allowRichText: false)) return false;


            foreach (var card in cards.EnumerateArray())
            {
                if (card.ValueKind != JsonValueKind.Object || !HasUniqueId(card, ids) ||
                    !card.TryGetProperty("blocks", out var blocks) ||
                       !HasValidBlocks(blocks, ids, allowRichText: true)) return false;
            }
        }
        return true;
    }

        private static bool HasValidBlocks(JsonElement blocks, HashSet<string> ids, bool allowRichText)
    {
        if (blocks.ValueKind != JsonValueKind.Array || blocks.GetArrayLength() > 50) return false;
        foreach (var block in blocks.EnumerateArray())
        {
            if (block.ValueKind != JsonValueKind.Object || !HasUniqueId(block, ids) ||
                !TryGetString(block, "type", out var type) ||
                (type != "highlight" && type != "closing" && (!allowRichText || type != "richText")) ||
                !block.TryGetProperty("html", out var html) || html.ValueKind != JsonValueKind.String)
                return false;
            if (!allowRichText && block.TryGetProperty("position", out var position) &&
                (position.ValueKind != JsonValueKind.String ||
                 (position.GetString() != "before" && position.GetString() != "after")))
                return false;
        }
        return true;
    }
    private static bool HasUniqueId(JsonElement element, HashSet<string> ids) =>
        HasValidId(element) && TryGetString(element, "id", out var id) && ids.Add(id);

    private static bool HasValidV1Structure(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return false;

        try
        {
            using var document = JsonDocument.Parse(json, JsonOptions);

            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
                return false;

            if (!root.TryGetProperty("version", out var version)
                || version.ValueKind != JsonValueKind.Number
                || !version.TryGetInt32(out var versionNumber)
                || versionNumber != 1)
            {
                return false;
            }

            if (!root.TryGetProperty("items", out var items)
                || items.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            var sectionCount = 0;

            foreach (var item in items.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                    return false;

                if (!HasValidId(item))
                    return false;

                if (!TryGetString(item, "type", out var type))
                    return false;

                switch (type)
                {
                    case "Section":
                        sectionCount++;


                        if (!TryGetString(item, "title", out var sectionTitle)
                            || string.IsNullOrWhiteSpace(sectionTitle))
                        {
                            return false;
                        }

                        if (!HasValidChildren(
                                item,
                                "items",
                                "CardText",
                                "HighlightText",
                                "ClosingText"))
                        {
                            return false;
                        }

                        break;

                    case "PageHighlights":
                        if (!HasValidChildren(
                                item,
                                "items",
                                "HighlightText"))
                        {
                            return false;
                        }

                        break;

                    case "PageClosings":
                        if (!HasValidChildren(
                                item,
                                "items",
                                "ClosingText"))
                        {
                            return false;
                        }

                        break;

                    default:
                        return false;
                }
            }

            return sectionCount >= 1;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool HasValidChildren(
        JsonElement parent,
        string propertyName,
        params string[] allowedTypes)
    {
        if (!parent.TryGetProperty(propertyName, out var children)
            || children.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        foreach (var child in children.EnumerateArray())
        {
            if (child.ValueKind != JsonValueKind.Object)
                return false;

            if (!HasValidId(child))
                return false;

            if (!TryGetString(child, "type", out var type)
                || !allowedTypes.Contains(type))
            {
                return false;
            }

            if (!child.TryGetProperty("text", out var text)
                || text.ValueKind != JsonValueKind.String)
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasValidId(JsonElement element)
    {
        return TryGetString(element, "id", out var id)
            && !string.IsNullOrWhiteSpace(id);
    }

    private static bool TryGetString(
        JsonElement element,
        string propertyName,
        out string value)
    {
        value = string.Empty;

        if (!element.TryGetProperty(propertyName, out var property)
            || property.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = property.GetString() ?? string.Empty;

        return true;
    }
}
