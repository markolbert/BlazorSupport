using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Ganss.Xss;

namespace J4JSoftware.BlazorSupport;

public static class BlogHtmlSanitizer
{
    private static readonly HtmlSanitizer Sanitizer = CreateSanitizer();
    private static readonly HtmlParser Parser = new();

    public static string Sanitize(string? html) =>
        string.IsNullOrEmpty(html) ? string.Empty : Sanitizer.Sanitize(html);

    public static string ToPlainText(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
            return string.Empty;

        var document = Parser.ParseDocument(html);
        var text = document.Body?.TextContent ?? string.Empty;
        return text.Trim();
    }

    private static HtmlSanitizer CreateSanitizer()
    {
        var sanitizer = new HtmlSanitizer();

        sanitizer.AllowedTags.Clear();
        foreach (var tag in new[]
        {
            "p", "br", "hr",
            "h1", "h2", "h3", "h4", "h5", "h6",
            "strong", "b", "em", "i", "u", "s", "del",
            "blockquote", "pre", "code",
            "ul", "ol", "li",
            "a", "img", "div", "span",
            "audio", "source", "iframe",
            "table", "thead", "tbody", "tfoot", "tr", "th", "td", "colgroup", "col"
        })
        {
            sanitizer.AllowedTags.Add(tag);
        }

        sanitizer.AllowedAttributes.Clear();
        foreach (var attr in new[] { "href", "target", "rel", "src", "alt", "title", "class", "width", "height", "colspan", "rowspan", "controls", "preload", "type", "loading", "data-map-id", "data-map-title" })
        {
            sanitizer.AllowedAttributes.Add(attr);
        }

        sanitizer.AllowedSchemes.Clear();
        sanitizer.AllowedSchemes.Add("http");
        sanitizer.AllowedSchemes.Add("https");
        sanitizer.AllowedSchemes.Add("mailto");

        sanitizer.AllowedCssProperties.Clear();

        sanitizer.PostProcessNode += (_, e) =>
        {
            if (e.Node is IHtmlAnchorElement anchor &&
                string.Equals(anchor.Target, "_blank", StringComparison.OrdinalIgnoreCase))
            {
                anchor.SetAttribute("rel", "noopener noreferrer");
            }
            else if (e.Node is IHtmlInlineFrameElement iframe)
            {
                // Allow only same-origin relative media embeds (e.g. /media/42)
                var src = iframe.Source;
                if (string.IsNullOrWhiteSpace(src) || !src.StartsWith("/", StringComparison.Ordinal) || src.StartsWith("//", StringComparison.Ordinal))
                {
                    iframe.Remove();
                }
            }
        };

        return sanitizer;
    }
}

